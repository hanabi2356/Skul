using UnityEngine;
using Zenject;

public class ItemShelf : MonoBehaviour, IInteractable
{
	[SerializeField, Label("Item 소환 위치")] private Transform _itemSpawnPosition;
	[SerializeField] private ItemShelfHudView _hudView;

	private ItemData _itemData;
	private ItemDataDTO _itemInfo;
	private GameObject _spawnedItem;
	[SerializeField]private bool _isInteractable = false;
	public ItemData ItemData => _itemData;
	public bool IsInteractable => _isInteractable;

	private  ICurrencyModel _currencyModel;

	private GameDataRepository _repository;

	/// <summary>
	/// Zenject로 재화 모델과 게임 데이터 저장소를 주입받는다
	/// </summary>
	/// <param name="currencyModel"></param>
	/// <param name="repository"></param>
	[Inject]
	public void Construct(ICurrencyModel currencyModel, GameDataRepository repository)
	{
		_currencyModel = currencyModel;
		_repository = repository;
	}

	/// <summary>
	/// 기존 아이템을 치우고 새 아이템을 진열한다
	/// Prefab은 에셋에서, 가격은 에셋의 ItemID로 찾은 DB 데이터에서 가져온다
	/// DB에 없는 아이템이면 진열하지 않고 비워 둔다
	/// </summary>
	/// <param name="data">진열할 아이템 에셋 (ItemID, Sprite, Prefab 제공)</param>
	public void SetItem(ItemData data)
	{
		Clear();
		if (data == null) return;

		ItemDataDTO itemInfo = _repository.GetItemData(data.ItemID);
		if( itemInfo == null ) return;


		_itemData = data;
		_itemInfo = itemInfo;

		if(data.ItemPrefab != null)
		{
			_spawnedItem = Instantiate(data.ItemPrefab, _itemSpawnPosition);
		}

		if(_hudView != null)
		{
			_hudView.SetPrice(_itemInfo.ItemPrice);
		}
	}

	/// <summary>
	/// 진열 중인 아이템 데이터와 오브젝트를 제거하고 가격 표시를 숨긴다
	/// </summary>
	public void Clear()
	{
		_itemData = null;
		_itemInfo = null;
		if(_spawnedItem != null)
		{
			Destroy(_spawnedItem);
			_spawnedItem = null;
		}

		if(_hudView != null)
		{
			_hudView.Hide();
		}
	}

	/// <summary>
	/// DB 가격만큼 골드를 차감해 아이템을 구매라고 진열대를 비운다
	/// 이미 구매했거나, 아이템이 없거나 골드가 부족하면 아무 일도 하지 않는다
	/// </summary>
	public void Interact()
	{
		if (_isInteractable) return;
		if(_itemInfo == null) return;

		if (_currencyModel.TrySpend(ECurrencyType.Gold, _itemInfo.ItemPrice) == false) return;

		_isInteractable = true;
		Clear();
	}
}
