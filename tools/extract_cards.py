"""
從現有卡牌類別（Assets/Script/Card/Bard/**/*.cs）抽出第一版表格：
  Assets/Resources/Data/Cards.csv   數值表（一張卡一列）
  Assets/Resources/Data/Text.csv    文本表（key, zh-TW, en）
  tools/reports/extract_report.md   需要人工確認的項目

用法：python tools/extract_cards.py      （在專案根目錄執行）
注意：這是「一次性搬家」工具。表格建好後以表格為準，不要再重跑覆蓋（會蓋掉手動修改）；
     重跑前會檢查表格是否已存在，需加 --force 才會覆蓋。
"""
import csv, glob, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CARD_DIR = os.path.join(ROOT, 'Assets', 'Script', 'Card', 'Bard')
OUT_DIR = os.path.join(ROOT, 'Assets', 'Resources', 'Data')
REPORT = os.path.join(ROOT, 'tools', 'reports', 'extract_report.md')

ELEMENT = {'Basic': 'basic', 'Fire': 'fire', 'Water': 'water', 'Wind': 'wind'}
# 程式欄位 → 表格欄位
BASE_FIELDS = {'cost': 'cost', 'baseDamage': 'damage', 'baseAttackTime': 'hits', 'baseGuard': 'guard',
               'baseDraw': 'draw', 'baseMagicNumber': 'magic'}
UP_HELPERS = {'UpgradeDamage': 'damage', 'UpgradeGuard': 'guard', 'UpgradeDraw': 'draw',
              'UpgradeMagicNumber': 'magic'}
NUM_COLS = ['cost', 'damage', 'hits', 'guard', 'draw', 'magic', 'magic2', 'advance', 'advance2']
COLUMNS = (['id', 'element', 'type', 'target', 'rarity', 'cost', 'damage', 'hits', 'guard', 'draw',
            'magic', 'magic2', 'advance', 'advance2', 'action', 'special', 'tags',
            'up_cost_to', 'up_damage', 'up_hits', 'up_guard', 'up_draw', 'up_magic', 'up_magic2',
            'up_advance', 'up_advance2', 'up_tags', 'field_map'])
PLACEHOLDER_COLS = ['damage', 'guard', 'draw', 'magic', 'magic2', 'advance', 'advance2']


def body(s, pat):
    m = re.search(pat, s)
    if not m: return ''
    i = m.end(); d = 1
    while d and i < len(s):
        d += {'{': 1, '}': -1}.get(s[i], 0); i += 1
    return s[m.end():i - 1]


def num(v):
    v = v.strip().rstrip('fF')
    try:
        f = float(v)
        return int(f) if f == int(f) else f
    except ValueError:
        return None


def fmt(v):
    return '' if v is None or v == '' else str(v)


def is_timeline(name):
    n = name.lower()
    return 'advance' in n or 'delay' in n


def concat_to_template(expr, ident_map, unknown):
    """ "獲得" + baseMagicNumber + "點力量"  →  獲得{magic}點力量 """
    out = []
    for tok in re.finditer(r'"((?:[^"\\]|\\.)*)"|([A-Za-z_]\w*)', expr):
        if tok.group(1) is not None:
            out.append(tok.group(1))
        else:
            ident = tok.group(2)
            col = ident_map.get(ident)
            if col: out.append('{' + col + '}')
            else:
                out.append('{' + ident + '}'); unknown.append(ident)
    return ''.join(out)


def main():
    force = '--force' in sys.argv
    cards_csv = os.path.join(OUT_DIR, 'Cards.csv')
    if os.path.exists(cards_csv) and not force:
        print('表格已存在，不覆蓋（以表格為準）。真的要重建請加 --force。'); return

    rows, texts, report = [], [], {'auto': [], 'literal': [], 'custom': [], 'upgrade_desc': [],
                                   'hardcoded': [], 'unknown_ident': [], 'notes': []}
    for path in sorted(glob.glob(os.path.join(CARD_DIR, '**', '*.cs'), recursive=True)):
        name = os.path.basename(path)[:-3]
        element = ELEMENT.get(os.path.basename(os.path.dirname(path)), '')
        s = open(path, encoding='utf-8-sig').read()
        ctor = re.sub(r'//.*', '', body(s, r'public\s+' + name + r'\s*\(\s*\)\s*\{'))  # 去掉行尾註解
        row = {c: '' for c in COLUMNS}
        row.update(id=name, element=element, hits=1)

        # --- 建構子 ---
        disp = desc = updesc = ''
        desc_expr = None
        tags = []
        for m in re.finditer(r'^\s*(\w+)\s*(\|?=)\s*(.+?);\s*$', ctor, re.M):
            field, op, val = m.group(1), m.group(2), m.group(3).strip()
            if field == 'cardDisplayName': disp = val.strip('"')
            elif field == 'cardDiscription': desc_expr = val
            elif field == 'UpgradeDiscription': updesc = val.strip('"')
            elif field == 'cardTarget': row['target'] = val.split('.')[-1]
            elif field == 'cardType': row['type'] = val.split('.')[-1]
            elif field == 'cardRarity': row['rarity'] = val.split('.')[-1]
            elif field == 'actionType': row['action'] = val.split('.')[-1]
            elif field == 'specialType': row['special'] = val.split('.')[-1]
            elif field == 'tags': tags += re.findall(r'CardTag\.(\w+)', val)
            elif field in BASE_FIELDS: row[BASE_FIELDS[field]] = num(val)
        if not row['rarity']:
            report['notes'].append(f'{name}：建構子沒設 cardRarity（預設 BASIC）'); row['rarity'] = 'BASIC'
        row['tags'] = '|'.join(dict.fromkeys(tags))

        # --- 自訂欄位 → 通用欄位 ---
        ident_map = {'baseDamage': 'damage', 'baseGuard': 'guard', 'baseDraw': 'draw',
                     'baseMagicNumber': 'magic', 'baseAttackTime': 'hits', 'cost': 'cost'}
        field_map = []
        for typ, fname, val in re.findall(
                r'^\s*(?:public|private|protected)\s+(?!static)(int|float)\s+(\w+)\s*=\s*([-\d.]+f?)\s*;', s, re.M):
            v = num(val)
            if is_timeline(fname):
                col = 'advance' if row['advance'] == '' else ('advance2' if row['advance2'] == '' else None)
            else:
                col = 'magic' if row['magic'] == '' else ('magic2' if row['magic2'] == '' else None)
            if col is None:
                report['custom'].append(f'{name}.{fname}={val}：通用欄位不夠用，需人工處理'); continue
            row[col] = v; ident_map[fname] = col; field_map.append(f'{col}={fname}')
            report['custom'].append(f'{name}.{fname} → {col}（{v}）')
        row['field_map'] = ';'.join(field_map)

        # --- 說明文字 → 模板 ---
        unknown = []
        if desc_expr is not None:
            desc = concat_to_template(desc_expr, ident_map, unknown) if '+' in desc_expr or not desc_expr.startswith('"') \
                else desc_expr.strip('"')
        if unknown: report['unknown_ident'].append(f'{name}：說明引用了未知變數 {unknown}')
        desc = auto_placeholders(name, desc, row, report)

        # --- 升級 ---
        up = re.sub(r'//.*', '', body(s, r'override\s+void\s+Upgrade\s*\(\s*\)\s*\{'))
        for m in re.finditer(r'(Upgrade\w+)\s*\(\s*([-\d.]+f?)\s*\)', up):
            helper, v = m.group(1), num(m.group(2))
            if helper == 'UpgradeBaseCost': row['up_cost_to'] = v
            elif helper in UP_HELPERS: row['up_' + UP_HELPERS[helper]] = v
        up_tags = re.findall(r'tags\s*\|=\s*CardTag\.(\w+)', up)
        row['up_tags'] = '|'.join(dict.fromkeys(up_tags))
        for m in re.finditer(r'^\s*(\w+)\s*(\+=|-=|=)\s*([-\d.]+f?)\s*;', up, re.M):
            field, op, v = m.group(1), m.group(2), num(m.group(3))
            if field == 'cost': row['up_cost_to'] = v; continue
            col = ident_map.get(field)
            if not col or col not in NUM_COLS: continue
            delta = v if op == '+=' else (-v if op == '-=' else v - (row[col] or 0))
            row['up_' + col] = delta
        if re.search(r'cardDiscription\s*=', up):
            report['upgrade_desc'].append(f'{name}：升級時整段改寫說明（改用佔位符後應可自動正確，P2 確認）')

        # --- Use() 裡寫死的數字（P2 要搬進表格才調得到平衡）---
        logic = ''.join(body(s, r'override\s+void\s+' + fn + r'\s*\([^)]*\)\s*\{')
                        for fn in ['Use', 'ApplyEffects', 'UseS', 'InitialEffect'])
        lits = [x for x in re.findall(r'(?<![\w.])(-?\d+(?:\.\d+)?)f?(?![\w.])', logic) if x not in ('0', '1', '-1')]
        if lits: report['hardcoded'].append(f'{name}：{", ".join(lits)}')

        rows.append(row)
        texts.append((f'card.{name}.name', disp, ''))
        texts.append((f'card.{name}.desc', desc, ''))
        if updesc: texts.append((f'card.{name}.upgrade', updesc, ''))

    os.makedirs(OUT_DIR, exist_ok=True)
    with open(cards_csv, 'w', encoding='utf-8-sig', newline='') as f:
        w = csv.DictWriter(f, fieldnames=COLUMNS); w.writeheader()
        for r in rows: w.writerow({k: fmt(v) for k, v in r.items()})
    with open(os.path.join(OUT_DIR, 'Text.csv'), 'w', encoding='utf-8-sig', newline='') as f:
        w = csv.writer(f); w.writerow(['key', 'zh-TW', 'en']); w.writerows(texts)
    write_report(rows, report)
    print(f'{len(rows)} 張卡 → {cards_csv}')
    print(f'{len(texts)} 條文本 → Text.csv；報告 → {REPORT}')


def auto_placeholders(name, desc, row, report):
    """說明裡的數字若「唯一」對應某個數值欄位就換成 {欄位}；對不上或有歧義的保留原數字並記錄。"""
    # 數字後面接的字 → 優先對應的欄位（解決「傷害 8、格擋也 8」這類同值歧義）
    CONTEXT = [('點傷害', ['damage']), ('傷害', ['damage']), ('點格擋', ['guard']), ('格擋', ['guard']),
               ('%', ['advance', 'advance2']), ('張', ['draw', 'magic', 'magic2'])]

    def repl(m):
        n = num(m.group(1)); rest = desc[m.end():m.end() + 3]
        if n is None: return m.group(0)
        if rest.startswith('次') and row['hits'] == n and n > 1:
            report['auto'].append(name); return '{hits}'
        cands = [c for c in PLACEHOLDER_COLS if row[c] != '' and row[c] == n]
        for word, cols in CONTEXT:
            if rest.startswith(word):
                ctx = [c for c in cands if c in cols]
                if len(ctx) == 1: cands = ctx
                break
        if len(cands) == 1:
            report['auto'].append(name); return '{' + cands[0] + '}'
        report['literal'].append(f'{name}：「{m.group(1)}」' + ('（多個欄位同值：' + ','.join(cands) + '）' if cands else '（沒有對應欄位，可能寫死在程式裡）'))
        return m.group(0)
    # 注意：Python 的 \w 含中文，這裡只能用英數判斷邊界
    return re.sub(r'(?<![{A-Za-z0-9_.])(\d+(?:\.\d+)?)(?![A-Za-z0-9_}.])', repl, desc)


def write_report(rows, r):
    os.makedirs(os.path.dirname(REPORT), exist_ok=True)
    L = ['# 抽表報告（extract_cards.py 自動產生）', '',
         f'- 卡牌數：{len(rows)}',
         f'- 說明自動換成佔位符的卡：{len(set(r["auto"]))} 張', '']
    sec = [('說明裡保留原數字的地方（P2 把程式寫死的數字搬進表格後再換佔位符）', r['literal']),
           ('Use() 等邏輯裡寫死的數字（調平衡要改程式的地方，P2 搬進表格）', r['hardcoded']),
           ('自訂欄位對應到通用欄位', r['custom']),
           ('升級時整段改寫說明的卡', r['upgrade_desc']),
           ('說明引用未知變數', r['unknown_ident']),
           ('其他', r['notes'])]
    for title, items in sec:
        L += [f'## {title}（{len(items)}）', ''] + [f'- {x}' for x in items] + ['']
    open(REPORT, 'w', encoding='utf-8').write('\n'.join(L))


if __name__ == '__main__':
    main()
