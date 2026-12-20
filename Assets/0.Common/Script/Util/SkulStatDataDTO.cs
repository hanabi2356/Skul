using System;
using UnityEngine;

[Serializable]
public class SkulStatDataDTO 
{
	public string ID;
	public string Name;
	public string SkulType;
	public string Rarity;
	public float TakeDamageMultiply;
	public float PhysicalAttack;
	public float MagicAttack;
	public float AttackSpeed;
	public float MoveSpeed;
	public float ConcentrationSpeed;
	public float SkillCoolDownSpeed;
	public float SwapCoolDownSpeed;
	public float QuintessenceCoolDownSpeed;
	public float CriticalProbablility;
	public float CriticalDamageMultiply;
	public int JumpMaxCount;
	public int DashMaxCount;
}
