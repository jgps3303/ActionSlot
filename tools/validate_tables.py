"""
檢查卡牌表格是否正確。改完 Cards.csv / Text.csv 後執行：
    python tools/validate_tables.py
有 ERROR 時結束碼為 1（遊戲會讀錯或找不到卡）；WARN 是建議修正（術語、格式）。
"""
import csv, glob, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA = os.path.join(ROOT, 'Assets', 'Resources', 'Data')
SCRIPT = os.path.join(ROOT, 'Assets', 'Script')

NUM_COLS = ['cost', 'damage', 'hits', 'guard', 'draw', 'magic', 'magic2', 'advance', 'advance2', 'duration', 'up_duration',
            'up_cost_to', 'up_damage', 'up_hits', 'up_guard', 'up_draw', 'up_magic', 'up_magic2',
            'up_advance', 'up_advance2']
PLACEHOLDERS = {'cost', 'damage', 'hits', 'guard', 'draw', 'magic', 'magic2', 'advance', 'advance2', 'duration'}
ELEMENTS = {'basic', 'fire', 'water', 'wind'}

# 術語表（CLAUDE.md「卡牌文本術語表」）：(正規表示式, 說明)
GLOSSARY = [
    (r'費用|容量|能量', '回合資源用「行動槽」、卡的花費用「佔用格數」'),
    (r'(?<!\[)消耗(?!\])', '「消耗」只用於關鍵字 [消耗]；花費請用「佔用格數」'),
    (r'護盾|護甲', '防禦一律寫「格擋值」'),
    (r'格擋(?!值)', '寫「格擋值」'),
    (r'點(灼傷|易傷|弱點|虛弱|點燃)', 'buff 數量用「層」'),
    (r'(\d|\})(灼傷|易傷|弱點|虛弱|點燃)', 'buff 數量要加「層」（例：2層虛弱）'),
    (r'這張牌|此牌|本行動卡|抽\d+張牌', '卡牌一律稱「行動卡／此行動卡」'),
    (r'捨去', '用「捨棄」'),
    (r'延遲', '時間軸用「推遲」'),
    (r'全部敵人', '用「所有敵人」'),
    (r'我方全部單位|我方全體單位', '用「我方全體」'),
    (r'全部召喚物|我方召喚物', '用「所有召喚物」'),
    (r'(?<!\[)固有(?!\])', '卡牌關鍵字要加中括號：[固有]'),
]

errors, warns = [], []


def err(m): errors.append(m)
def warn(m): warns.append(m)


def read_csv(name):
    path = os.path.join(DATA, name)
    if not os.path.exists(path):
        err(f'找不到 {path}'); return []
    raw = open(path, 'rb').read()
    if not raw.startswith(b'\xef\xbb\xbf'):
        warn(f'{name} 不是 UTF-8 BOM：用 Excel 開中文可能亂碼（另存時選「CSV UTF-8」）')
    return list(csv.DictReader(open(path, encoding='utf-8-sig', newline='')))


def normalize(path, default_folder):
    """與 CardDatabase.NormalizeAssetPath 相同規則：轉成 Resources 底下、不含副檔名的路徑。"""
    p = path.strip().replace('\\', '/')
    i = p.lower().rfind('resources/')
    if i >= 0: p = p[i + len('resources/'):]
    slash, dot = p.rfind('/'), p.rfind('.')
    if dot > slash: p = p[:dot]
    if '/' not in p and default_folder: p = default_folder + '/' + p
    return p


def asset_exists(path, default_folder):
    base = os.path.join(ROOT, 'Assets', 'Resources', *normalize(path, default_folder).split('/'))
    return any(not f.endswith('.meta') for f in glob.glob(base + '.*'))


def cs_enum(name):
    src = open(os.path.join(SCRIPT, 'Card', 'CardData.cs'), encoding='utf-8-sig').read()
    m = re.search(r'enum\s+' + name + r'\s*\{([^}]*)\}', src)
    return {re.sub(r'\s*=.*', '', x).strip() for x in re.sub(r'//.*', '', m.group(1)).split(',') if x.strip()}


# ---------- 效果指令（RunCommands.cs）與事件腳本（EventScript.cs） ----------
COMMANDS = {'money', 'hp', 'maxhp', 'heal', 'card.reward', 'card.add', 'card.remove', 'card.upgrade', 'dice.face',
            'dice.enchant', 'move', 'battle', 'relic', 'anchor', 'unanchor'}
NUM = r'[+-]?\d+(~\d+)?%?(\|[+-]?\d+(~\d+)?%?)*'


def split_top(s, sep):
    out, depth, cur = [], 0, ''
    for ch in s:
        if ch == '(': depth += 1
        elif ch == ')': depth -= 1
        if ch == sep and depth == 0: out.append(cur); cur = ''
        else: cur += ch
    out.append(cur)
    return [x.strip() for x in out if x.strip()]


def check_commands(script, where, ctx):
    """ctx：card_ids、pools、effects、encounters、event_ids"""
    for part in split_top(script or '', ';'):
        m = re.fullmatch(r'([a-z.]+)\s*(?:\((.*)\))?', part, re.S)
        if not m: err(f'{where}：指令「{part}」格式錯誤（應為 名稱(參數)）'); continue
        name, args = m.group(1), split_top(m.group(2) or '', ',')
        if name not in COMMANDS: err(f'{where}：未知指令「{name}」'); continue
        a = lambda i: args[i] if i < len(args) else ''
        if name in ('money', 'hp', 'maxhp', 'move') and not re.fullmatch(NUM, a(0)): err(f'{where}：{name} 的數值「{a(0)}」格式錯誤')
        if name == 'heal' and not re.fullmatch(NUM, a(0)): err(f'{where}：heal 的數值「{a(0)}」格式錯誤')
        if name == 'card.reward' and a(0) not in ctx['pools'] and a(0).upper() not in ('NORMAL', 'RARE', 'EPIC'):
            err(f'{where}：card.reward 的池「{a(0)}」不在 RewardPools.csv（也不是稀有度）')
        if name == 'card.add' and a(0) not in ctx['card_ids']: err(f'{where}：card.add 的卡「{a(0)}」不存在')
        if name in ('card.remove', 'card.upgrade') and a(0) not in ('', 'choose', 'random') and a(0) not in ctx['card_ids']:
            err(f'{where}：{name} 的參數「{a(0)}」應為 choose/random/卡牌id')
        if name == 'dice.face' and (a(0) not in ('', 'choose', 'random') and not a(0).isdigit() or not re.fullmatch(NUM, a(1))):
            err(f'{where}：dice.face 寫法為 dice.face(choose|random|面, +n)')
        if name == 'dice.enchant':
            if a(0) == 'map': check_commands(a(1), where + '（地圖附魔）', ctx)
            elif a(0) == 'battle':
                if a(1) not in ctx['effects']: err(f'{where}：dice.enchant 的效果「{a(1)}」不在 EffectId')
            else: err(f'{where}：dice.enchant 第一個參數應為 map 或 battle')
        if name == 'battle' and a(0) not in ('', 'normal', 'elite', 'boss') and a(0) not in ctx['encounters']:
            err(f'{where}：battle 的「{a(0)}」不是 normal/elite/boss 或遭遇 id')
        if name == 'anchor' and a(0) and a(0) not in ctx['event_ids']: err(f'{where}：anchor 的事件「{a(0)}」不存在')
        if name == 'relic':
            if a(0) and a(0) not in ('random', 'common', 'rare', 'boss', 'shop', 'event') and a(0) not in ctx.get('relic_ids', set()):
                err(f'{where}：relic 的「{a(0)}」不是遺物池（random/common/rare/boss/shop）也不是遺物 id')
            if a(1) and a(1) != 'choose': err(f'{where}：relic 第二個參數只能是 choose')
        if name == 'stat': err(f'{where}：stat(...) 只能用在 passive 遺物')


EV_HEADER = {'event', 'title', 'image', 'acts', 'weight', 'once', 'random'}
EV_OPTION = {'require', 'do', 'chance', 'success', 'fail', 'goto', 'failgoto'}
COND = r'(money|hp|maxhp|lap|visits|act)\s*(>=|<=|==|!=|>|<)\s*-?\d+|!?has\(\s*\w+\s*\)'


def check_events(ctx):
    folder = os.path.join(ROOT, 'Assets', 'Resources', 'Events')
    files = sorted(glob.glob(os.path.join(folder, '*.txt')))
    for path in files:
        eid = os.path.splitext(os.path.basename(path))[0]
        W = f'Events/{eid}.txt'
        stages, gotos, stage, opt, head = {}, [], None, None, {}
        for n, raw in enumerate(open(path, encoding='utf-8-sig').read().split('\n'), 1):
            line = raw.strip()
            if line.startswith('#') or line.startswith('//'): continue
            if line.startswith('=='):
                stage = line[2:].strip()
                if stage in stages: err(f'{W} 第 {n} 行：階段「{stage}」重複')
                stages[stage] = 0; opt = None; continue
            if stage is None:
                if not line: continue
                m = re.fullmatch(r'([a-z]+)\s*:\s*(.*)', line)
                if not m or m.group(1) not in EV_HEADER: err(f'{W} 第 {n} 行：無法辨識的檔頭「{line}」'); continue
                head[m.group(1)] = re.sub(r'\s+#.*$', '', m.group(2)).strip(); continue
            if line.startswith('*'):
                opt = n; stages[stage] += 1
                text = line[1:]
                for t in re.findall(r'\{([^{}]*)\}', text):
                    if t != 'chance' and not re.fullmatch(NUM, t): err(f'{W} 第 {n} 行：選項文字的 {{{t}}} 只能是 {{chance}} 或 {{3|4|5}}')
                continue
            if opt is None or not line: continue
            if line == 'end': continue
            m = re.fullmatch(r'([a-z]+)\s*:\s*(.*)', line)
            if not m or m.group(1) not in EV_OPTION: err(f'{W} 第 {n} 行：選項裡無法辨識「{line}」'); continue
            k, v = m.group(1), re.sub(r'\s+#.*$', '', m.group(2)).strip()
            if k in ('do', 'success', 'fail'): check_commands(v, f'{W} 第 {n} 行', ctx)
            elif k == 'require':
                for c in split_top(v, ';'):
                    if not re.fullmatch(COND, c): err(f'{W} 第 {n} 行：條件「{c}」看不懂（見 Events/README.md）')
                    m2 = re.fullmatch(r'!?has\(\s*(\w+)\s*\)', c)
                    if m2 and m2.group(1) not in ctx['card_ids']: err(f'{W} 第 {n} 行：has 的卡「{m2.group(1)}」不存在')
            elif k == 'chance' and not re.fullmatch(NUM, v): err(f'{W} 第 {n} 行：chance「{v}」格式錯誤')
            elif k in ('goto', 'failgoto'): gotos.append((n, v))
        if head.get('event', eid) != eid: err(f'{W}：event: {head["event"]} 和檔名不一致')
        if 'title' not in head: warn(f'{W}：沒有 title')
        if 'start' not in stages: err(f'{W}：缺少 == start 階段')
        for st, cnt in stages.items():
            if cnt == 0: err(f'{W}：階段「{st}」沒有任何選項（玩家會卡住）')
        for n, g in gotos:
            if g != 'end' and g not in stages: err(f'{W} 第 {n} 行：goto 的階段「{g}」不存在')
        if head.get('image') and not asset_exists(head['image'], 'EventArt'): warn(f'{W}：找不到圖 {head["image"]}')
    return len(files)


# ---------- 遺物（Relics.cs / BattleRelics.cs） ----------
RUN_TRIGGERS = {'pickup', 'battle_end', 'pass_start', 'rest'}
BATTLE_TRIGGERS = {'battle_start', 'turn_start', 'card_played', 'hp_below_half', 'element_discarded', 'transmute'}
RELIC_STATS = {'draw', 'map_dice', 'shop_discount', 'card_choices', 'burn_bonus', 'card_cost', 'free_first'}
BATTLE_COMMANDS = {'guard', 'draw', 'heal', 'slot', 'effect', 'damage_all', 'lose_hp', 'advance', 'start',
                   'element_add', 'element_discard', 'element_base', 'element_trait', 'alchemy_base', 'transmute'}
ALCHEMY_TARGETS = {'oldest', 'newest', 'all'}   # 再加上元素 id
RELIC_RARITIES = {'common', 'rare', 'boss', 'shop', 'event'}


def check_battle_commands(script, where, ctx):
    for part in split_top(script or '', ';'):
        m = re.fullmatch(r'([a-z_.]+)\s*(?:\((.*)\))?', part, re.S)
        if not m or m.group(1) not in BATTLE_COMMANDS:
            err(f'{where}：「{part}」不是戰鬥指令（可用：{"、".join(sorted(BATTLE_COMMANDS))}）'); continue
        name, args = m.group(1), split_top(m.group(2) or '', ',')
        a = lambda i: args[i] if i < len(args) else ''
        if name == 'effect':
            if a(0) not in ctx['effects']: err(f'{where}：effect 的效果「{a(0)}」不在 EffectId')
            rest = args[1:]
            if rest and rest[-1] in ('self', 'enemies'): rest = rest[:-1]
            if not rest or len(rest) > 2 or not all(re.fullmatch(NUM, x) for x in rest):
                err(f'{where}：effect 寫法為 effect(效果, 值[, 回合][, self|enemies])')
            continue
        if name.startswith('element_') or name in ('alchemy_base', 'transmute'):
            els = ctx.get('alchemy_elements', set()); trs = ctx.get('alchemy_traits', set())
            tgt = lambda x: x in ALCHEMY_TARGETS or x in els
            if name == 'element_add':
                bits = [b.strip() for b in a(0).split('+')]
                if (bits[0] not in els and bits[0] != 'Random') or any(not re.fullmatch(r'[+-]?\d+', b) and b not in trs for b in bits[1:]):
                    err(f'{where}：element_add「{a(0)}」寫法為 元素+詞條+數字（例 A+Active+2）')
            elif name == 'element_discard':
                if a(0) and not tgt(a(0)): err(f'{where}：element_discard 的對象「{a(0)}」應為 oldest/newest/all/元素')
                if a(1) and not re.fullmatch(NUM, a(1)): err(f'{where}：element_discard 的數量「{a(1)}」格式錯誤')
            elif name == 'element_base':
                if not re.fullmatch(NUM, a(0)): err(f'{where}：element_base 的數值「{a(0)}」格式錯誤')
                if a(1) and not tgt(a(1)): err(f'{where}：element_base 的對象「{a(1)}」應為 oldest/newest/all/元素')
            elif name == 'element_trait':
                if a(0) not in trs or a(0) == 'Stone': err(f'{where}：element_trait 的詞條「{a(0)}」不在 AlchemyTraits.csv')
                if a(1) and not tgt(a(1)): err(f'{where}：element_trait 的對象「{a(1)}」應為 oldest/newest/all/元素')
            elif name == 'alchemy_base':
                if a(0) != 'all' and a(0) not in els: err(f'{where}：alchemy_base 的元素「{a(0)}」不存在')
                if not re.fullmatch(NUM, a(1)): err(f'{where}：alchemy_base 的數值「{a(1)}」格式錯誤')
            continue
        if not re.fullmatch(NUM, a(0)): err(f'{where}：{name} 的數值「{a(0)}」格式錯誤')
        if name in ('advance', 'start') and a(1) not in ('', 'self', 'enemies', 'all'):
            err(f'{where}：{name} 的對象「{a(1)}」應為 self/enemies/all')
        if name == 'start' and ctx.get('_trigger') != 'battle_start':
            err(f'{where}：start(...) 只能用在 battle_start')


def check_relics(ctx, tmap):
    rows = read_csv('Relics.csv')
    seen = set()
    for r in rows:
        rid = r['id']; W = f'Relics.csv：{rid}'
        if rid in seen: err(f'{W} 重複')
        seen.add(rid)
        if r['rarity'] not in RELIC_RARITIES: err(f'{W} 的 rarity「{r["rarity"]}」應為 {"/".join(sorted(RELIC_RARITIES))}')
        # 複合遺物：effect 寫「時機: 指令 / 時機: 指令」（與 Relics.ParseParts 相同規則）
        segs = split_top(r['effect'], '/')
        if segs and all(re.fullmatch(r'[a-z_]+\s*:.*', x, re.S) for x in segs):
            parts = [tuple(x.strip() for x in seg.split(':', 1)) for seg in segs]
        else:
            parts = [(r['trigger'], r['effect'])]
        for trig, eff in parts:
            ctx['_trigger'] = trig
            if trig in RUN_TRIGGERS: check_commands(eff, W, ctx)
            elif trig in BATTLE_TRIGGERS: check_battle_commands(eff, W, ctx)
            elif trig == 'passive':
                for part in split_top(eff, ';'):
                    m = re.fullmatch(r'stat\(\s*(\w+)\s*,\s*([+-]?\d+)\s*\)', part)
                    if not m: err(f'{W}：passive 的效果要寫 stat(名稱, 數值)，而不是「{part}」')
                    elif m.group(1) not in RELIC_STATS and not (m.group(1).startswith('alchemy_base_') and m.group(1)[13:] in ctx.get('alchemy_elements', set())): err(f'{W}：stat「{m.group(1)}」程式沒有讀（可用：{"、".join(sorted(RELIC_STATS))}）')
            else: err(f'{W} 的時機「{trig}」不存在')
        ctx.pop('_trigger', None)
        for col in ('per_battle', 'counter', 'charges'):
            if r.get(col) and not re.fullmatch(r'\d+', r[col]): err(f'{W} 的 {col}「{r[col]}」應為非負整數')
        if r.get('color') and not re.fullmatch(r'#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})', r['color']): err(f'{W} 的顏色格式錯誤')
        if r.get('class') and r['class'] not in ctx.get('classes', set()): err(f'{W} 的 class「{r["class"]}」不是 CardClass（{"/".join(sorted(ctx.get("classes", [])))}）')
        for k in ('name', 'desc'):
            if f'relic.{rid}.{k}' not in tmap: warn(f'Text.csv：缺少 relic.{rid}.{k}')
    boss = sum(1 for r in rows if r['rarity'] == 'boss')
    if 0 < boss < 3: warn(f'Relics.csv：頭目遺物只有 {boss} 個，王戰三選一會不足 3 個')
    return {r['id'] for r in rows}


CHARACTER_FOLDERS = ['Bard', 'Alchemist']   # Assets/Script/Card/<角色>/ 底下放卡牌類別


def card_class_files():
    return [p for c in CHARACTER_FOLDERS for p in glob.glob(os.path.join(SCRIPT, 'Card', c, '**', '*.cs'), recursive=True)]


# ---------- 鍊金術士（Alchemy.cs） ----------
def check_alchemy(cards, ctx, tmap):
    elements = {r['id']: r for r in read_csv('AlchemyElements.csv')}
    traits = {r['id']: r for r in read_csv('AlchemyTraits.csv')}
    for eid, r in elements.items():
        check_battle_commands(r['effect'], f'AlchemyElements.csv：{eid}', ctx)
        if f'alchemy.element.{eid}.name' not in tmap: warn(f'Text.csv：缺少 alchemy.element.{eid}.name')
    for tid, r in traits.items():
        if r.get('on_discard'): check_battle_commands(r['on_discard'], f'AlchemyTraits.csv：{tid} 的 on_discard', ctx)
        for col in ('power', 'damage', 'self_damage'):
            if not re.fullmatch(r'-?\d+', r[col] or '0'): err(f'AlchemyTraits.csv：{tid} 的 {col}「{r[col]}」應為整數')
        if tid != 'Stone' and f'alchemy.trait.{tid}.name' not in tmap: warn(f'Text.csv：缺少 alchemy.trait.{tid}.name')
    if 'Stone' not in traits: warn('AlchemyTraits.csv：沒有 Stone 列（賢者之石不會有強化）')
    ids = sorted(elements)
    seen = set()
    for r in read_csv('AlchemyCombos.csv'):
        key = ''.join(sorted(r['combo']))
        W = f'AlchemyCombos.csv：{r["combo"]}'
        if len(key) != 3 or any(ch not in elements for ch in key): err(f'{W} 應為 3 個元素（{"/".join(ids)}）'); continue
        if key in seen: err(f'{W} 和其他列是同一個組合（不看順序）')
        seen.add(key)
        check_battle_commands(r['effect'], W, ctx)
    import itertools
    for combo in itertools.combinations_with_replacement(ids, 3):
        if ''.join(combo) not in seen: warn(f'AlchemyCombos.csv：缺少組合 {"".join(combo)}（湊齊時只會觸發素材效果）')
    for c in cards:
        for col in ('alchemy', 'up_alchemy'):
            for part in filter(None, (x.strip() for x in (c.get(col) or '').split('|'))):
                bits = [b.strip() for b in part.split('+')]
                if bits[0] == 'Stone' and len(bits) == 1: continue
                if bits[0] not in elements and bits[0] != 'Random': err(f'Cards.csv：{c["id"]} 的 {col}「{part}」元素不在 AlchemyElements.csv（Random＝隨機元素）')
                for t in bits[1:]:
                    if re.fullmatch(r'[+-]?\d+', t): continue   # A+2＝基礎值加成
                    if t not in traits or t == 'Stone': err(f'Cards.csv：{c["id"]} 的 {col}「{part}」詞條「{t}」不在 AlchemyTraits.csv')


ENEMY_CMDS = {'attack', 'guard', 'buff', 'debuff', 'heal', 'advance', 'delay', 'slot_down', 'summon'}
ENEMY_WHO = {'self', 'allies', 'all'}
ENEMY_CONDS = {'start': 0, 'after': 1, 'hp_below': 1, 'alone': 0, 'allies_below': 1, 'every': 1}

def parse_commands(script):
    """'a(1,2); b' → [('a', ['1','2']), ('b', [])]；格式錯的回傳 (原字串, None)。"""
    out = []
    for part in split_top(script or '', ';'):
        m = re.fullmatch(r'([a-z_.]+)\s*(?:\((.*)\))?', part, re.S)
        out.append((m.group(1), split_top(m.group(2) or '', ',')) if m else (part, None))
    return out


def check_enemy_moves(enemies, effects, tmap):
    """EnemyMoves.csv：敵人存在、指令/效果/召喚對象/條件正確、每隻用 ScriptedAI 的敵人至少有一個一般招式。"""
    path = os.path.join(DATA, 'EnemyMoves.csv')
    if not os.path.exists(path): err('缺少 EnemyMoves.csv'); return
    moves = read_csv('EnemyMoves.csv')
    by_enemy = {}
    for r in moves: by_enemy.setdefault(r['enemy'], []).append(r)
    for r in moves:
        W = f'EnemyMoves.csv：{r["enemy"]}.{r["move"]}'
        if r['enemy'] not in enemies: err(f'{W} 的敵人不在 Enemies.csv'); continue
        if f'enemy.{r["enemy"]}.move.{r["move"]}' not in tmap: warn(f'Text.csv：缺少招式名稱 enemy.{r["enemy"]}.move.{r["move"]}')
        for col in ('weight', 'limit', 'repeat'):
            if r.get(col, '') and not re.fullmatch(r'\d+', r[col]): err(f'{W}：{col}「{r[col]}」應為非負整數')
        cmds = parse_commands(r['script'])
        if not cmds: err(f'{W}：script 是空的')
        for name, args in cmds:
            if args is None: err(f'{W}：指令「{name}」格式錯誤（應為 名稱(參數)）'); continue
            a = lambda i, args=args: args[i] if i < len(args) else ''
            if name not in ENEMY_CMDS: err(f'{W}：未知指令「{name}」（可用：{"、".join(sorted(ENEMY_CMDS))}）'); continue
            if name in ('buff', 'debuff'):
                if a(0) not in effects: err(f'{W}：{name} 的效果「{a(0)}」不在 EffectId')
                nums = [x for x in args[1:] if x not in ENEMY_WHO]
                if not nums or not all(re.fullmatch(NUM, x) for x in nums): err(f'{W}：{name} 寫法為 {name}(效果, 值[, 回合][, 對象])')
                if name == 'debuff' and any(x in ENEMY_WHO for x in args): err(f'{W}：debuff 一律給玩家，不用寫對象')
            elif name == 'summon':
                if a(0) not in enemies: err(f'{W}：召喚的「{a(0)}」不在 Enemies.csv')
                if a(1) and not re.fullmatch(NUM, a(1)): err(f'{W}：summon 的數量「{a(1)}」格式錯誤')
            else:
                if not re.fullmatch(NUM, a(0)): err(f'{W}：{name} 的數值「{a(0)}」格式錯誤')
                if name == 'attack' and a(1) and not re.fullmatch(NUM, a(1)): err(f'{W}：attack 的段數「{a(1)}」格式錯誤')
                if name in ('guard', 'heal', 'advance') and a(1) and a(1) not in ENEMY_WHO: err(f'{W}：{name} 的對象「{a(1)}」應為 self/allies/all')
        for part in filter(None, (x.strip() for x in r.get('cond', '').split('&'))):
            m = re.fullmatch(r'(\w+)(?:\((.*)\))?', part)
            if not m or m.group(1) not in ENEMY_CONDS: err(f'{W}：未知條件「{part}」（可用：{"、".join(ENEMY_CONDS)}）'); continue
            arg = (m.group(2) or '').strip()
            if ENEMY_CONDS[m.group(1)] and not arg: err(f'{W}：條件 {m.group(1)} 需要參數')
            if m.group(1) == 'after' and arg not in {x['move'] for x in by_enemy[r['enemy']]}: err(f'{W}：after({arg}) 不是這隻敵人的招式')
            if m.group(1) in ('hp_below', 'allies_below', 'every') and not re.fullmatch(r'\d+', arg): err(f'{W}：{m.group(1)} 的參數應為整數')
    for eid, e in enemies.items():
        if e['ai'] not in ('ScriptedAI',): continue
        normal = [x for x in by_enemy.get(eid, []) if not x.get('cond') and x.get('weight', '') not in ('', '0')]
        if not normal: err(f'EnemyMoves.csv：{eid} 沒有一般招式（cond 空白且 weight > 0），沒有條件成立時會不知道要做什麼')


def main():
    cards = read_csv('Cards.csv')
    texts = read_csv('Text.csv')
    enums = {c: cs_enum(e) for c, e in [('type', 'CardType'), ('target', 'CardTarget'), ('rarity', 'CardRarity'),
                                         ('action', 'ActionType'), ('special', 'SpecialType')]}
    tag_names = cs_enum('CardTag') - {'None'}

    factory = set(re.findall(r'\{\s*"(\w+)"', open(os.path.join(SCRIPT, 'Card', 'CardFactory.cs'), encoding='utf-8-sig').read()))
    classes = {os.path.basename(p)[:-3] for p in card_class_files()}

    # --- Cards.csv ---
    ids = [r['id'] for r in cards]
    for d in sorted({i for i in ids if ids.count(i) > 1}): err(f'Cards.csv：卡牌 id 重複「{d}」')
    by_id = {r['id']: r for r in cards}
    for i in sorted(set(ids) - factory): err(f'Cards.csv：「{i}」沒有在 CardFactory 註冊')
    for i in sorted(factory - set(ids)): err(f'CardFactory 的「{i}」在 Cards.csv 沒有資料')
    for i in sorted(set(ids) - classes): warn(f'Cards.csv：「{i}」沒有同名類別檔（純表格卡請忽略）')

    for r in cards:
        cid = r['id']
        if r['element'] not in ELEMENTS: err(f'{cid}：element「{r["element"]}」不在 {sorted(ELEMENTS)}')
        for col, allowed in enums.items():
            v = r[col]
            if (col in ('type', 'target', 'rarity') or v) and v not in allowed:
                err(f'{cid}：{col}「{v}」不在 {sorted(allowed)}')
        for col in ('tags', 'up_tags'):
            for t in filter(None, r[col].split('|')):
                if t not in tag_names: err(f'{cid}：{col} 的「{t}」不在 {sorted(tag_names)}')
        for col in NUM_COLS:
            v = r.get(col, '')
            if v == '': continue
            try: float(v)
            except ValueError: err(f'{cid}：{col}「{v}」不是數字')
        if r['cost'] == '': err(f'{cid}：cost 不能空白')

    # --- 外觀素材（有填才檢查；空白＝預設樣式，不算錯）---
    for r in cards:
        for col, folder in (('art', 'CardArt'), ('frame', 'CardStyle'), ('background', 'CardStyle')):
            a = r.get(col, '').strip()
            if a and not asset_exists(a, folder):
                warn(f'{r["id"]}：{col}「{a}」找不到素材（應在 Assets/Resources/{normalize(a, folder)}.png 等）')

    # --- CardStyle.csv：每個稀有度/類型/屬性都要有樣式，顏色格式、素材要存在 ---
    styles = {s['key']: s for s in read_csv('CardStyle.csv')}
    need = ([f'rarity.{x}' for x in enums['rarity']] + [f'type.{x}' for x in enums['type']] +
            [f'element.{x}' for x in ELEMENTS] + ['cost'])
    for k in need:
        if k not in styles: warn(f'CardStyle.csv：缺少「{k}」（會用內建預設色）')
    for k, s in styles.items():
        c = s.get('color', '').strip()
        if c and not re.fullmatch(r'#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})', c):
            err(f'CardStyle.csv：{k} 的顏色「{c}」格式錯誤（例：#FF8800 或 #FF8800CC）')
        img = s.get('image', '').strip()
        if img and not asset_exists(img, 'CardStyle'):
            warn(f'CardStyle.csv：{k} 的 image「{img}」找不到素材')

    # --- 程式用到的欄位，表格不能空白（空白＝0，效果會直接失效）---
    FIELD_COL = {'baseDamage': 'damage', 'baseGuard': 'guard', 'baseDraw': 'draw', 'baseMagicNumber2': 'magic2',
                 'baseMagicNumber': 'magic', 'baseAdvance2': 'advance2', 'baseAdvance': 'advance', 'baseDuration': 'duration'}
    for path in card_class_files():
        cid = os.path.basename(path)[:-3]
        if cid not in by_id: continue
        src = re.sub(r'//[^\n]*', '', open(path, encoding='utf-8-sig').read())
        for field, col in FIELD_COL.items():
            if re.search(r'\b' + field + r'\b', src) and by_id[cid].get(col, '') == '':
                err(f'{cid}：程式用到 {field}，但 Cards.csv 的 {col} 是空的（會變成 0）')

    # --- Text.csv ---
    keys = [t['key'] for t in texts]
    for d in sorted({k for k in keys if keys.count(k) > 1}): err(f'Text.csv：key 重複「{d}」')
    tmap = {t['key']: t for t in texts}
    for k in [f'type.{x}' for x in enums['type']] + [f'element.{x}' for x in ELEMENTS]:
        if k not in tmap or not tmap[k]['zh-TW'].strip(): warn(f'Text.csv：缺少卡面標籤 {k}')
    # buff 顯示：每個 EffectId 都要有顏色（CardStyle effect.*）與短名/全名（Text effect.*.short/.name）
    ec_src = open(os.path.join(SCRIPT, 'Effect', 'EffectController.cs'), encoding='utf-8-sig').read()
    effect_ids = [re.sub(r'\s*=.*', '', x).strip() for x in
                  re.sub(r'//[^\n]*', '', re.search(r'enum\s+EffectId\s*\{([^}]*)\}', ec_src).group(1)).split(',') if x.strip()]
    for eid in effect_ids:
        if f'effect.{eid}' not in styles: warn(f'CardStyle.csv：缺少 buff 顏色 effect.{eid}')
        for part in ('short', 'name'):
            if f'effect.{eid}.{part}' not in tmap: warn(f'Text.csv：缺少 buff 名稱 effect.{eid}.{part}')
    for cid in ids:
        for part in ('name', 'desc'):
            k = f'card.{cid}.{part}'
            if k not in tmap or not tmap[k]['zh-TW'].strip(): err(f'Text.csv：缺少 {k}')
    for t in texts:
        m = re.match(r'card\.(\w+)\.(\w+)$', t['key'])
        if not m: continue
        cid, part = m.groups()
        if cid not in by_id: err(f'Text.csv：{t["key"]} 對應的卡牌不存在'); continue
        zh = t['zh-TW']
        for ph in re.findall(r'\{(\w+)\}', zh):
            if ph not in PLACEHOLDERS: err(f'{t["key"]}：未知佔位符 {{{ph}}}')
            elif by_id[cid].get(ph, '') == '': err(f'{t["key"]}：用了 {{{ph}}} 但 Cards.csv 該欄是空的')
        for pat, why in GLOSSARY:
            hit = re.search(pat, zh)
            if hit: warn(f'術語 {t["key"]}：「{hit.group(0)}」→ {why}')

    # --- 冒險資料：Decks / Enemies / Encounters ---
    ai_classes = {os.path.basename(p)[:-3] for p in glob.glob(os.path.join(SCRIPT, 'Enemy', '**', '*.cs'), recursive=True)}
    ai_names = set()
    for p in glob.glob(os.path.join(SCRIPT, 'Enemy', '**', '*.cs'), recursive=True):
        ai_names.update(re.findall(r'class\s+(\w+)\s*:\s*(?:BaseEnemyAI|ScriptedAI)\b', open(p, encoding='utf-8-sig').read()))
    enemies = {r['id']: r for r in read_csv('Enemies.csv')}
    for eid, r in enemies.items():
        if r['ai'] not in ai_names: err(f'Enemies.csv：{eid} 的 AI「{r["ai"]}」不存在（可用：{sorted(ai_names)}）')
        for col in ('hp', 'speed', 'width', 'height'):
            try: float(r[col])
            except ValueError: err(f'Enemies.csv：{eid} 的 {col}「{r[col]}」不是數字')
        if r['color'] and not re.fullmatch(r'#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})', r['color']):
            err(f'Enemies.csv：{eid} 的顏色「{r["color"]}」格式錯誤')
        if f'enemy.{eid}.name' not in tmap: warn(f'Text.csv：缺少敵人名稱 enemy.{eid}.name')
    check_enemy_moves(enemies, set(effect_ids), tmap)
    tiers = {}
    for r in read_csv('Encounters.csv'):
        if r['tier'].lower() not in ('normal', 'elite', 'boss'): err(f'Encounters.csv：{r["id"]} 的 tier「{r["tier"]}」應為 normal/elite/boss')
        for e in filter(None, (x.strip() for x in r['enemies'].split('|'))):
            if e not in enemies: err(f'Encounters.csv：{r["id"]} 的敵人「{e}」不在 Enemies.csv')
        tiers.setdefault((r['act'], r['tier'].lower()), 0)
        tiers[(r['act'], r['tier'].lower())] += 1
    for t in ('normal', 'elite', 'boss'):
        if ('1', t) not in tiers: warn(f'Encounters.csv：第 1 大關沒有 {t} 遭遇')
    for r in read_csv('Decks.csv'):
        if r['card'] not in by_id: err(f'Decks.csv：{r["deck"]} 的卡「{r["card"]}」不存在')

    # --- 棋盤：TileTypes / BoardTemplates ---
    ttypes = {r['id']: r for r in read_csv('TileTypes.csv')}
    if 'start' not in ttypes: err('TileTypes.csv：缺少 start（起點）')
    for tid, r in ttypes.items():
        if r['color'] and not re.fullmatch(r'#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})', r['color']): err(f'TileTypes.csv：{tid} 顏色格式錯誤')
        for col in ('reshuffle', 'min_gap', 'start_buffer'):
            if not re.fullmatch(r'\d+', r[col] or '0'): err(f'TileTypes.csv：{tid} 的 {col}「{r[col]}」應為非負整數')
        if f'tile.{tid}.name' not in tmap: warn(f'Text.csv：缺少格子名稱 tile.{tid}.name')
    btmpl = read_csv('BoardTemplates.csv')
    for r in btmpl:
        size = int(r['size'])
        if r['filler'] and r['filler'] not in ttypes: err(f'BoardTemplates.csv：{r["id"]} 的 filler「{r["filler"]}」不在 TileTypes')
        extra = [c for c in r if c not in ('id', 'act', 'size', 'rolls', 'filler') and c not in ttypes]
        if extra: err(f'BoardTemplates.csv：欄位 {extra} 不是格子種類（TileTypes.csv 的 id）')
        total = sum(int(r[c] or 0) for c in r if c in ttypes and c not in ('start', r['filler']))
        if total > size - 1: err(f'BoardTemplates.csv：{r["id"]} 指定格子共 {total} 個，超過 {size - 1} 格')
    if btmpl and not any(r['act'] == '1' for r in btmpl): warn('BoardTemplates.csv：沒有第 1 大關的模板')

    # --- 獎勵指令與事件腳本 ---
    effects = set(effect_ids)
    ectx = {'card_ids': set(by_id), 'pools': {r['pool'] for r in read_csv('RewardPools.csv')}, 'effects': effects,
            'encounters': {r['id'] for r in read_csv('Encounters.csv')},
            'event_ids': {os.path.splitext(os.path.basename(f))[0] for f in glob.glob(os.path.join(ROOT, 'Assets', 'Resources', 'Events', '*.txt'))}}
    ectx['relic_ids'] = {r['id'] for r in read_csv('Relics.csv')}
    ectx['alchemy_elements'] = {r['id'] for r in read_csv('AlchemyElements.csv')}
    ectx['alchemy_traits'] = {r['id'] for r in read_csv('AlchemyTraits.csv')}
    ectx['classes'] = cs_enum('CardClass')
    for r in read_csv('Rewards.csv'): check_commands(r['commands'], f'Rewards.csv：{r["id"]}', ectx)
    n_events = check_events(ectx)
    check_relics(ectx, tmap)
    check_alchemy(cards, ectx, tmap)
    for r in read_csv('Shop.csv'):
        if r['key'] == 'card_pool':
            if r['value'] not in ectx['pools']: err(f'Shop.csv：card_pool「{r["value"]}」不在 RewardPools.csv')
        elif not re.fullmatch(NUM, r['value']): err(f'Shop.csv：{r["key"]} 的值「{r["value"]}」應為數字或範圍（例 45~55）')

    # --- 其他語言：有翻譯時佔位符必須和 zh-TW 一致；統計完成度 ---
    langs = [c for c in (texts[0].keys() if texts else []) if c not in ('key', 'zh-TW')]
    coverage = {}
    for lang in langs:
        done = 0
        for t in texts:
            tr = (t.get(lang) or '').strip()
            if not tr: continue
            done += 1
            if sorted(re.findall(r'\{\w+\}', tr)) != sorted(re.findall(r'\{\w+\}', t['zh-TW'])):
                err(f'{t["key"]}：{lang} 的佔位符和 zh-TW 不一致（{tr}）')
        coverage[lang] = done

    # --- 輸出 ---
    for m in errors: print('ERROR', m)
    for m in warns: print('WARN ', m)
    print(f'\n{len(cards)} 張卡、{len(texts)} 條文本、{n_events} 個事件：{len(errors)} 個錯誤、{len(warns)} 個警告')
    for lang, done in coverage.items():
        print(f'翻譯 {lang}：{done}/{len(texts)} 條（未翻譯的顯示 zh-TW）')
    sys.exit(1 if errors else 0)


if __name__ == '__main__':
    main()
