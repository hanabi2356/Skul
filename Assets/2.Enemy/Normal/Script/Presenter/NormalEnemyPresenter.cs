using UnityEngine;
using Zenject;

public class NormalEnemyPresenter : MonoBehaviour
{
	[SerializeField] private string _enemyID = "101";


	private IEnemyStatModel _statModel;
	private INormalEnemyView _view;
	private EnemyDataLoader _dataLoader;
	private NormalEnemyFSMMachine _fsm;
	private NormalEnemyAnimController _animController;
	private NormalEnemyAttackController _attackController;
	private NormalEnemyRegistry _enemyRegistry;
	private INormalEnemyHudView _hudView;
	private bool _isInitialized;
	private ICurrencyModel _currencyModel;

	/// <summary>
	/// 의존성을 주입받도 스탯 적용 -> FSM 시작 -> 이벤트 구독 -> 래지스트리 등록 순으로 초기화한다
	/// 데이터는 GameDataRepository가 이미 로드해 두었으므로 별도의 캐시 로드 호출(EnemyStatDataCache) 없이 바로 조회한다
	/// </summary>
	/// <param name="statModel">이 적 인스턴스의 스탯 모델 (HP, 최종 스탯 계산)</param>
	/// <param name="view">이 적의 View (이동, 애니메이션 이벤트 리스너 보유)</param>
	/// <param name="dataLoader">적 스탯 조회 창구 (SceneContext 공유)</param>
	/// <param name="fsm">이 적의 상태 머신</param>
	/// <param name="animController">상태에 따른 애니메이션 제어</param>
	/// <param name="attackController">공격 시작/종료 처리</param>
	/// <param name="enemyRegistry">씬의 일반 적 목록 관리 (SceneContext 공유)</param>
	/// <param name="hudview">머리 위 HP HUD View</param>
	/// <param name="currencyModel">처치 시 골드 지급용 재화 모델</param>
	[Inject]
	public void Initialize(IEnemyStatModel statModel,
		INormalEnemyView view,
		EnemyDataLoader dataLoader,
		NormalEnemyFSMMachine fsm,
		NormalEnemyAnimController animController,
		NormalEnemyAttackController attackController,
		NormalEnemyRegistry enemyRegistry,
		INormalEnemyHudView hudview,
		ICurrencyModel currencyModel)
	{
		_statModel = statModel;
		_view = view;
		_dataLoader = dataLoader;
		_fsm = fsm;
		_animController = animController;
		_attackController = attackController;
		_enemyRegistry = enemyRegistry;
		_hudView = hudview;
		_currencyModel = currencyModel;

		if (_view == null)
		{
			Debug.LogError("NormalEnemyView가 주입되지 않았습니다.");
			return;
		}

		EnemyStatDataDTO data = _dataLoader.Get(_enemyID);
		if (data != null)
		{
			_statModel.UpdateFinalStat(data);
		}
		else
		{
			Debug.LogError($"EnemyStat 로드 실패 [ID: {_enemyID}]");
			return;
		}

		_fsm.BootUp();
		SubscribeEvent();
		_isInitialized = true;
		
		if(_enemyRegistry != null)
		{
			_enemyRegistry.Registry(this);
		}
	}

	/// <summary>
	/// HUD를 초기화하고 처음에는 숨겨둔다
	/// </summary>
	private void Start()
	{
		if (_hudView == null) return;

		_hudView.Initialize();
		_hudView.Hide();
		
	}

	/// <summary>
	/// 매 프레임 플레이어 위치를 View에 전달하고, 현재 상태 실행과 애니메이션 갱신을 한다(사망 시 중단)
	/// </summary>
	void Update()
	{
		if (_isInitialized == false || _view == null) return;
		if (_fsm.CurrentStateEnum == ENormalEnemyState.Dead) return;

		var playerTransform = PlayerTransformProvider.PlayerTransform;
		if (playerTransform == null) return;
		

		_view.UpdateTargetPosition(playerTransform.position);
		_fsm.CurrentState?.Execute();
		_animController?.UpdateAnimation(_fsm.CurrentStateEnum);
	}

	/// <summary>
	/// HP 변경 이벤트와 애니메이션 공격 이벤트(시작/종료)를 구한다
	/// </summary>
	private void SubscribeEvent()
	{
		_statModel.OnHPChanged += OnHPChanged;

		

		if (_view.AnimEventListener != null)
		{
			_view.AnimEventListener.OnAttackStart += _attackController.OnAttackStart;
			_view.AnimEventListener.OnAttackEnd += _attackController.OnAttackEnd;
		}
		else
		{
			Debug.LogWarning("NormalEnemyAnimEventListener가 없습니다. 공격 애니 이벤트를 연결하세요.", this);
		}
	}

	/// <summary>
	/// 외부(플레이어 공격 등)에서 호출
	/// </summary>
	public void ApplyDamage(int damage)
	{
		if (_isInitialized == false || _statModel.IsDead) return;
		_statModel.TakeDamage(damage);
	}

	/// <summary>
	/// HP가 0 이하면 사망 처리와 골드 지급, 아니면 HUD 갱신 후 피격 상태로 전환한다
	/// </summary>
	/// <param name="currentHP">변경된 현재 HP</param>
	private void OnHPChanged(int currentHP)
	{

		if (currentHP <= 0)
		{
			_hudView?.Hide();
			_fsm.ChangeState(_fsm.DeadState, ENormalEnemyState.Dead);
			_currencyModel.CurrencyAdd(ECurrencyType.Gold, _statModel.FinalDropGold);
			return;
		}

		_hudView?.Show(currentHP, _statModel.MaxHP);

		if (_fsm.CurrentStateEnum != ENormalEnemyState.Hit
			&& _fsm.CurrentStateEnum != ENormalEnemyState.Dead)
		{
			_fsm.ChangeState(_fsm.HitState, ENormalEnemyState.Hit);
		}
	}

	/// <summary>
	/// 비활성화 시 HUD를 숨기고 구독한 이벤트를 해제한 뒤 레지스트리에서 제거한다
	/// </summary>
	private void OnDisable()
	{
		if (_isInitialized == false) return;

		_hudView?.Hide();

		if (_statModel != null)
		{
			_statModel.OnHPChanged -= OnHPChanged;
		}

		if (_view?.AnimEventListener != null && _attackController != null)
		{
			_view.AnimEventListener.OnAttackStart -= _attackController.OnAttackStart;
			_view.AnimEventListener.OnAttackEnd -= _attackController.OnAttackEnd;
		}

		if (_enemyRegistry != null)
		{
			_enemyRegistry.Unregistry(this);
		}
	}
}
