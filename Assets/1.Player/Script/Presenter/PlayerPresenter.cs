using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using Zenject;

public class PlayerPresenter : MonoBehaviour
{
	//게임 시작 시 장착할 기본 Skul의 ID(시트 SkulStatData의 LittleBone)
	private const string DefaultSkulID = "1001";

	private IPlayerStatModel _statModel;
	private IPlayerView _view;
	private SkulDataLoader _dataLoader;
	private PlayerMoveController _moveController;
	private PlayerAttackController _attackController;
	private PlayerAnimController _animController;
	private PlayerFSMMachine _fsm;
	private IPlayerHudView _hudView;
	private ICurrencyModel _currencyModel;
	private PlayerInteractController _interactController;
	[SerializeField] private DefaultStatData _defaultStatData;

	private bool _isInitialized = false;

	/// <summary>
	/// Zenject로 의존성을 주입받고, 기본 Skul 스탯을 적용한 뒤 FMS을 시작한다
	/// </summary>
	/// <param name="statModel">플레이어 최종 스탯과 HP를 관리하는 모델</param>
	/// <param name="view">플레이어 입력과 Transform을 제공하는 뷰</param>
	/// <param name="dataLoader">Skul ID로 스탯을 조회하는 로더</param>
	/// <param name="moveController">이동, 점프, 대쉬 처리 컨트롤러</param>
	/// <param name="attackController">공격 처리 컨트롤러</param>
	/// <param name="animController">애니메이션 전환 컨트롤러</param>
	/// <param name="fsm">플레이어 상태 머신</param>
	/// <param name="hudView">HP와 재화를 표시하는 HUD 뷰</param>
	/// <param name="currencyModel">재화 보유량을 관리하는 모델</param>
	/// <param name="playerInteractController">상호작용 처리 컨트롤러</param>
	[Inject]
	public void Initialize(IPlayerStatModel statModel, 
		IPlayerView view, 
		SkulDataLoader dataLoader,
		PlayerMoveController moveController,
		PlayerAttackController attackController,
		PlayerAnimController animController,
		PlayerFSMMachine fsm,
		IPlayerHudView hudView,
		ICurrencyModel currencyModel,
		PlayerInteractController playerInteractController)
	{
		
		_statModel = statModel;
		_view = view;
		_dataLoader = dataLoader;
		_moveController = moveController;
		_attackController = attackController;
		_animController = animController;
		_fsm = fsm;
		_hudView = hudView;
		_currencyModel = currencyModel;
		_interactController = playerInteractController;


		SkulStatDataDTO loadData = _dataLoader.SkulStatDataLoad(DefaultSkulID);
		SubscribeEvent();
		_statModel.UpdateFinalStat(_defaultStatData, loadData);

		_fsm.BootUp();

		_isInitialized = true;
		PlayerTransformProvider.Resgister(_view.PlayerTransform);
	}
	private void Awake()
	{
	}

	/// <summary>
	/// UI 초기화 시 오류가 나는걸 막기 위해 한 프레임 대기 후 실행 하기위한 코루틴
	/// </summary>
	/// <returns></returns>
	private IEnumerator Start()
	{
		yield return null;
		if (_hudView == null) yield break;

		_hudView.Initialize();

		SetInitUI();

	}

	/// <summary>
	/// 뷰 입력, 스탯, 공격, 상호작용, 재화 이벤트를 각 처리 함수에 연결한다
	/// </summary>
	private void SubscribeEvent()
	{
		if (_view == null) return;
		
		if (_moveController != null)
		{
			_view.OnMove += _moveController.SetMoveInput;
			_view.OnJump += _moveController.TryJump;
			_view.OnPlatformIgnore += _moveController.TryPlatformIgnore;
			_view.OnDash += _moveController.TryDash;
		}

		if(_statModel != null)
		{
			_statModel.OnChangeHp += OnHPChanged;
			_statModel.OnStatCaculated += OnStatCaculated;
		}

		if(_attackController != null)
		{
			_view.OnAttack += _attackController.TryAttack;
			SubscribeAttackEvent();
		}


		if(_interactController != null)
		{
			_view.OnInteract += _interactController.TryInteract;
		}

		if(_currencyModel != null)
		{
			_currencyModel.OnChangeCurrency += OnCurrencyChanged;
		}

	}

	/// <summary>
	/// 공격 애니메이션의 시작, 종료 이벤트를 공격 및 이동 컨트롤러에 연결한다
	/// </summary>
	private void SubscribeAttackEvent()
	{
		if (_view.PlayerAnimEventListener != null)
		{
			_view.PlayerAnimEventListener.OnAttackStart += _attackController.OnAttackStart;
			_view.PlayerAnimEventListener.OnAttackStart += _moveController.OnAttackDash;
			_view.PlayerAnimEventListener.OnAttackEnd += _attackController.OnAttackEnd;

		}
		else
		{
			Debug.Log("PlayerAnimEventLitner null");
		}
	}

	/// <summary>
	/// 플레이어가 살아 있을 때 데미지를 모델에 전달한다
	/// </summary>
	/// <param name="damage">적의 공격으로 받은 데미지</param>
	public void ApplyDamage(int damage)
	{
		if (_isInitialized == false || _statModel.CurrentHP <= 0) return;
		_statModel.TakeDamage(damage);
	}

	/// <summary>
	/// HP 변경 시 HUD를 갱신하고 피격 또는 사망 상태로 전환한다
	/// </summary>
	/// <param name="currentHP">변경된 후의 현재 HP</param>
	private void OnHPChanged(int currentHP)
	{
		_hudView.SetHP(currentHP, _statModel.MaxHP);

		if (currentHP <= 0)
		{
			_fsm.ChangeState(_fsm.DeadState, EPlayerState.Dead);
			return;
		}

		if (_fsm.CurrentStateEnum != EPlayerState.Hit && _fsm.CurrentStateEnum != EPlayerState.Dead)
		{
			_fsm.ChangeState(_fsm.HitState, EPlayerState.Hit);
		}
	}

	/// <summary>
	/// 재화 변경 시 HUD에 표시한다
	/// </summary>
	/// <param name="type">변경된 재화의 종류</param>
	/// <param name="currentAmount">변경된 후의 보유량</param>
	private void OnCurrencyChanged(ECurrencyType type, int currentAmount)
	{
		_hudView?.SetCurrency(type, currentAmount);
	}

	/// <summary>
	/// HP와 모든 재화의 초기값을 HUD에 표시한다
	/// </summary>
	private void SetInitUI()
	{
		_hudView.SetHP(_statModel.CurrentHP, _statModel.MaxHP);
		
		foreach(ECurrencyType type in Enum.GetValues(typeof(ECurrencyType)))
		{
			_currencyModel.SetAmount(type, 10000);
			_hudView.SetCurrency(type, _currencyModel.GetCurrency(type));
		}
	}

	/// <summary>
	/// 최종 스탯 계산이 끝나면 HUD의 HP표시를 갱신한다
	/// </summary>
	private void OnStatCaculated()
	{
		_hudView.SetHP(_statModel.CurrentHP, _statModel.MaxHP);
	}

	/// <summary>
	/// 물리 주기마다 이동 컨트롤러를 갱신한다
	/// </summary>
	private void FixedUpdate()
	{
		if (_isInitialized == false) return;
		_moveController.FixedTick();
		
	}

	/// <summary>
	/// 매 프레임 현재 상태, 콤보 시간, 애니메이션을 갱신한다
	/// </summary>
	private void Update()
	{
		if (_isInitialized == false) return;

		_fsm.CurrentState?.Execute();
		_attackController.ComboCoolDown();
		_animController.ChangeAnim(_fsm.CurrentStateEnum, _attackController.AttackCount);
	}

	/// <summary>
	/// 비활성화될 때 연결한 이벤트를 해제하고 플레이어 Transform 등록을 취소한다
	/// </summary>
	private void OnDisable()
	{
		if (_isInitialized == false) return;
		if (_view == null || _moveController == null || _attackController == null) return;

		_view.OnMove -= _moveController.SetMoveInput;
		_view.OnJump -= _moveController.TryJump;
		_view.OnPlatformIgnore -= _moveController.TryPlatformIgnore;
		_view.OnDash -= _moveController.TryDash;
		_view.OnAttack -= _attackController.TryAttack;
		_statModel.OnChangeHp -= OnHPChanged;
		_statModel.OnStatCaculated -= OnStatCaculated;

		if(_currencyModel != null)
		{
			_currencyModel.OnChangeCurrency -= OnCurrencyChanged;
		}

		if (_view.PlayerAnimEventListener != null)
		{
			_view.PlayerAnimEventListener.OnAttackStart -= _attackController.OnAttackStart;
			_view.PlayerAnimEventListener.OnAttackStart -= _moveController.OnAttackDash;
			_view.PlayerAnimEventListener.OnAttackEnd -= _attackController.OnAttackEnd;
		}

		PlayerTransformProvider.Unregister();
	}

	
}

