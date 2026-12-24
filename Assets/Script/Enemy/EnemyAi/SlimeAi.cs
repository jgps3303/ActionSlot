/// <summary>場景裡直接擺的測試史萊姆（沒有 enemyId）：沿用 EnemyMoves.csv 的 Slime 招式。冒險中的敵人一律用 ScriptedAI。</summary>
public class SlimeAI : ScriptedAI
{
    protected override string DefaultEnemy => "Slime";
}
