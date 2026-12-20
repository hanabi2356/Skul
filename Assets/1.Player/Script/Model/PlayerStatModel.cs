using System;
using UnityEngine;

public class PlayerStatModel : IPlayerStatModel
{
	public int MaxHP { get; private set; }

	public int CurrentHP { get; private set; }

	public float FinalTakeDamageMultiply { get; private set; }

	public float FinalPhysicsAttack { get; private set; }

	public float FinalMagicAttack { get; private set; }

	public float FinalAttackSpeed { get; private set; }

	public float FinalMoveSpeed { get; private set; }

	public float FinalConcentrationSpeed { get; private set; }

	public float FinalSkillCoolDownSpeed { get; private set; }

	public float FinalSwapCoolDownSpeed { get; private set; }

	public float FinalQuintessenceCoolDownSpeed { get; private set; }

	public float FinalCriticalProbablility { get; private set; }

	public float FinalCriticalDamageMultiply { get; private set; }

	public float FinalJumpForce { get; private set; }

	public float FinalFallMultiply { get; private set; }

	public int FinalJumpMaxCount { get; private set; }

	public float FinalDashForce { get; private set; }

	public float FinalDashCoolTime { get; private set; }

	public float FinalDashDuration { get; private set; }

	public int FinalDashMaxCount { get; private set; }

	public float FinalAttackCountResetDelay { get; private set; }

	public int FinalMaxAttackCount { get; private set; }

	public float FinalInputBufferTime { get; private set; }


	public event Action<int> OnChangeHp;
	public event Action OnStatCaculated;

	private DefaultStatData _defaultStatData;

	private SkulStatDataDTO _currentSkulStatData;

	/// <summary>
	/// 공통 기본 스탯을 저장한다
	/// </summary>
	/// <param name="defaultStatData">모든 Skul이 공유하는 기본 스탯</param>
	public void SetDefaultStatData(DefaultStatData defaultStatData)=> _defaultStatData = defaultStatData;
	

	/// <summary>
	/// 기본 스탯에 Skul별 배수를 곱해 최종 스탯을 계산하고 완료 이벤트를 통지한다
	/// 둘 중 하나라도 null이면 계산하지 않는다
	/// </summary>
	/// <param name="defaultStatData">모든 Skul이 공유하는 기본 스탯</param>
	/// <param name="currentSkulStatData">DB에서 로드한 현재 Skul의 스탯</param>
	public void UpdateFinalStat(DefaultStatData defaultStatData, SkulStatDataDTO currentSkulStatData)
	{
		if (defaultStatData == null || currentSkulStatData == null) return;

		MaxHP = defaultStatData.HP;
		if(CurrentHP <= 0 )
		{
			CurrentHP = MaxHP;
		}
		else
		{
			CurrentHP = Mathf.Min(CurrentHP, MaxHP);
		}

		FinalTakeDamageMultiply = defaultStatData.TakeDamageMultiply * currentSkulStatData.TakeDamageMultiply;

		FinalPhysicsAttack = defaultStatData.PhysicsAttack * currentSkulStatData.PhysicalAttack;
		FinalMagicAttack = defaultStatData.MagicAttack * currentSkulStatData.MagicAttack;

		FinalAttackSpeed = defaultStatData.AttackSpeed * currentSkulStatData.AttackSpeed;
		FinalMoveSpeed = defaultStatData.MoveSpeed * currentSkulStatData.MoveSpeed;
		FinalConcentrationSpeed = defaultStatData.ConcentrationSpeed * currentSkulStatData.ConcentrationSpeed;

		FinalSkillCoolDownSpeed = defaultStatData.SkillCoolDown * currentSkulStatData.SkillCoolDownSpeed;
		FinalSwapCoolDownSpeed = defaultStatData.SwpaCoolDown * currentSkulStatData.SwapCoolDownSpeed;
		FinalQuintessenceCoolDownSpeed = defaultStatData.QuitessenceCoolDown * currentSkulStatData.QuintessenceCoolDownSpeed;

		FinalCriticalProbablility = defaultStatData.CriticalProbablility * currentSkulStatData.CriticalProbablility;
		FinalCriticalDamageMultiply = defaultStatData.CriticalDamageMultiply * currentSkulStatData.CriticalDamageMultiply;

		FinalJumpForce = defaultStatData.JumpForce;
		FinalFallMultiply = defaultStatData.FallMultiply;
		FinalJumpMaxCount = currentSkulStatData.JumpMaxCount;

		FinalDashForce = defaultStatData.DashForce;
		FinalDashCoolTime = defaultStatData.DashCoolTime;
		FinalDashDuration = defaultStatData.DashDuration;
		FinalDashMaxCount = currentSkulStatData.DashMaxCount;

		FinalAttackCountResetDelay = defaultStatData.AttackCountResetDelay;
		FinalMaxAttackCount = defaultStatData.MaxAttackCount;
		FinalInputBufferTime= defaultStatData.InputBufferTime;

		OnStatCaculated?.Invoke();

	}

	/// <summary>
	/// 현재 HP에서 데미지를 빼고 HP 변경 이벤트를 통지한다
	/// </summary>
	/// <param name="damage">피격으로 받은 데미지</param>
	public void TakeDamage(int damage)
	{
		if(CurrentHP != 0)
		{
			CurrentHP -= damage;
		}
		OnChangeHp?.Invoke(CurrentHP);
	}

	/// <summary>
	/// 현재 Skul의 스탯을 교체하고 최종 스탯을 다시 계산한다
	/// </summary>
	/// <param name="currentSkulStatData">DB에서 로드한, 새로 적용할 Skul의 스탯</param>
	public void SetSkulStatData(SkulStatDataDTO currentSkulStatData)
	{
		_currentSkulStatData = currentSkulStatData;

		UpdateFinalStat(_defaultStatData, _currentSkulStatData);
	}


}
