using UnityEngine;

/*public enum ItemRarity
{
	Common,
	Rare,
	Unique,
	Legendary
}*/
/// <summary>
/// DB에 넣을 수 없는 아이템의 Sprite와 Prefab을 보관하는 에셋
/// 이름, 등급, 가격은 ItemID로 GameDataRepository에서 조회한다
/// </summary>
[CreateAssetMenu(fileName = "ItemData", menuName = "Create Scriptable Objects/Create ItemData")]
public class ItemData : ScriptableObject
{
	//DB의 ItemsData 테이블과 연결하는 키 (시트의 itemID와 같은 값, 예: "1")
	[SerializeField] private string _itemID;
	[SerializeField] private Sprite _itemSprite;
	[SerializeField] private GameObject _itemPrefab;

	public Sprite ItemSprite => _itemSprite;
	public GameObject ItemPrefab => _itemPrefab;
	public string ItemID => _itemID;

	
	/*[SerializeField] private string _itemName;
	[SerializeField] private ItemRarity _itemRarity;
	[SerializeField] private int _itemPrice;*/
	/*public string ItemName => _itemName;
	public ItemRarity ItemRarity => _itemRarity;
	public int ItemPrice => _itemPrice;*/



}
