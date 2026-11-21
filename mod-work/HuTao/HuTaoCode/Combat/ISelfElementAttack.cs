namespace HuTao.Combat;

/// <summary>
/// 卡牌自带元素施加的攻击牌标记（如雷！）：
/// 这类牌的伤害不触发武器附着（附着补充第 2 条：自带对应元素的攻击牌不受附魔影响）。
/// SelfElement 非空时（如火属性伤害），卡面预览按该元素模拟反应倍率实时显示增伤。
/// </summary>
public interface ISelfElementAttack
{
	/// <summary>卡牌自带的施加元素；null 表示不参与卡面倍率预览（默认）。</summary>
	ElementType? SelfElement => null;

	/// <summary>自带元素的附加层数（默认 1，与武器附着一致）。</summary>
	int SelfElementStacks => 1;
}
