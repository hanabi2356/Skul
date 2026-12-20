using UnityEngine;
using Zenject;

public class BossEnemyPresenter : MonoBehaviour
{
	[SerializeField] private string _enemyID = "301";

	private IEnemyStatModel _statModel;
	private IBossEnemyView _view;
	private EnemyDataLoader _dataLoader;
	private BossEnemyFSMMachine _fsm;
	private ICurrencyModel _currencyModel;
	private bool _isInitialized;
	private BossEnemyAnimController _animController;
	private BossEnemySkillController _skillController;

	/// <summary>
	/// 의존성을 주입받고 스탯 적용 → FSM 시작 → 이벤트 구독 순으로 초기화한다
	/// 데이터는 GameDataRepository가 이미 로드해 두었으므로 별도의 캐시 로드 호출(EnemyStatDataToCache) 없이 바로 조회한다
	/// </summary>
	/// <param name="statModel">보스 인스턴스의 스탯 모델 (HP, 최종 스탯 계산)</param>
	/// <param name="view">보스 View (이동, 페이즈, 애니메이션 이벤트 리스너 보유)</param>
	/// <param name="dataLoader">적 스탯 조회 창구 (SceneContext 공유)</param>
	/// <param name="fsm">보스 상태 머신</param>
	/// <param name="currencyModel">처치 시 골드 지급용 재화 모델</param>
	/// <param name="animController">상태·스킬·페이즈에 따른 애니메이션 제어</param>
	/// <param name="skillController">보스 스킬 선택·실행·취소 제어</param>
	[Inject]
	public void Initialized(IEnemyStatModel statModel,
		IBossEnemyView view,
		EnemyDataLoader dataLoader,
		BossEnemyFSMMachine fsm,
		ICurrencyModel currencyModel,
		BossEnemyAnimController animController,
		BossEnemySkillController skillController)
	{
		_statModel = statModel;
		_view = view;
		_dataLoader = dataLoader;
		_fsm = fsm;
		_currencyModel = currencyModel;
		_animController = animController;
		_skillController = skillController;
		if (_view == null)
		{
			Debug.LogError("BossEnemyView가 주입되지 않았습니다.");
			return;
		}
		var data = _dataLoader.Get(_enemyID);
		if (data == null)
		{
			Debug.LogError($"EnemyStat 로드 실패 [ID: {_enemyID}]");
			return;
		}
		_statModel.UpdateFinalStat(data);
		_fsm.BootUp();
		SubscribeEvent();
		_isInitialized = true;
	}
	
	/// <summary>
	/// 매 프레임 플레이어 위치 전달, 상태 실행, Idle일 때 스킬 시도, 스킬 쿨타임 갱신, 애니메이션 갱신을 한다 (사망 시 중단)
	/// </summary>
	void Update()
	{
		if (!_isInitialized || _view == null) return;
		if (_fsm.CurrentStateEnum == EBossEnemyState.Dead) return;
		var player = PlayerTransformProvider.PlayerTransform;
		if (player == null) return;
		_view.UpdateTargetPosition(player.position);
		_fsm.CurrentState?.Execute();

		if(_fsm.CurrentStateEnum == EBossEnemyState.Idle)
		{
			_skillController.TryUseSkill();
		}

		_skillController.Tick();

		_animController?.UpdateAnimation(_fsm.CurrentStateEnum, _skillController.CurrentSkillNumber, _view.CurrentPhase);
	}

	/// <summary>
	/// 외부(플레이어 공격 등)에서 호출해 보스에게 피해를 준다
	/// </summary>
	/// <param name="damage">받을 피해량</param>
	public void ApplyDamage(int damage)
	{
		if (!_isInitialized || _statModel.IsDead) return;
		_statModel.TakeDamage(damage);
	}

	/// <summary>
	/// HP 변경 이벤트와 애니메이션 공격 이벤트(타격/종료)를 구독한다
	/// </summary>
	private void SubscribeEvent()
	{
		_statModel.OnHPChanged += OnHPChanged;
		if (_view.AnimEventListener != null)
		{
			_view.AnimEventListener.OnAttackHit += _skillController.OnAttackHit;
			_view.AnimEventListener.OnAttackEnd += _skillController.OnAttackEnd;
		}
		else
		{
			Debug.LogWarning("BossEnemyAnimEventListener가 없습니다. 공격 애니 이벤트를 연결하세요.", this);
		}
	}

	/// <summary>
	/// HP 변화에 따라 사망, 2페이즈 전환(HP 50% 이하), 피격 상태 전환을 처리한다
	/// </summary>
	/// <param name="currentHP">변경된 현재 HP</param>
	private void OnHPChanged(int currentHP)
	{
		if (currentHP <= 0)
		{
			_fsm.ChangeState(_fsm.DeadState, EBossEnemyState.Dead);
			_currencyModel?.CurrencyAdd(ECurrencyType.Gold, _statModel.FinalDropGold);
			_skillController.Cancel();
			return;
		}

		float hpRate = (float)currentHP / _statModel.MaxHP;
		if (_view.CurrentPhase == 1 && hpRate <= 0.5f)
		{
			_skillController?.Cancel();
			_view.SetPhase(2);
			_fsm.ChangeState(_fsm.PhaseChangeState, EBossEnemyState.PhaseChange);
			return;
		}

		// 보스 전용 분기 예시:
		// if (페이즈 조건) → PhaseChange
		// if (그로기 조건) → Groggy
		// else Hit (Idle/Attack 중일 때만)
		if (_fsm.CurrentStateEnum != EBossEnemyState.Hit
		&& _fsm.CurrentStateEnum != EBossEnemyState.Dead
		&& _fsm.CurrentStateEnum != EBossEnemyState.PhaseChange
		&& _fsm.CurrentStateEnum != EBossEnemyState.groggy)
		{
			_skillController?.Cancel(); 
			_fsm.ChangeState(_fsm.HitState, EBossEnemyState.Hit);
		}
	}

	/// <summary>
	/// 비활성화 시 구독한 HP·애니메이션 이벤트를 해제한다
	/// </summary>
	private void OnDisable()
	{
		if (!_isInitialized) return;
		if (_statModel != null)
		{
			_statModel.OnHPChanged -= OnHPChanged;
		}
		if (_view?.AnimEventListener != null && _skillController != null)
		{
			_view.AnimEventListener.OnAttackHit -= _skillController.OnAttackHit;
			_view.AnimEventListener.OnAttackEnd -= _skillController.OnAttackEnd;
		}

	}
}
