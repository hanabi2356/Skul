using UnityEngine;
using UnityEngine.UIElements;

public class ItemShelfHudView : MonoBehaviour
{
	[SerializeField] private UIDocument _uiDocument;

	private UnityEngine.UIElements.Label _priceLabel;

	private void LateUpdate()
	{
		
	}


	/// <summary>
	/// 현재 UIDocument 화면에서 가격 라벨을 찾아 저장한다
	/// 화면이 아직 없으면 예전 라벨을 쓰지 않도록 null로 비워 둔다
	/// </summary>
	public void Initialize()
	{
		_priceLabel = null;
		if(_uiDocument == null || _uiDocument.rootVisualElement == null) return;
		_priceLabel = _uiDocument.rootVisualElement.Q<UnityEngine.UIElements.Label>("ItemPrice");
	}

	/// <summary>
	/// 가격 UI를 켜고 가격을 표시한다
	/// UIDocument는 다시 켜질 때 라벨을 새로 만들므로, 표시할 때마다 라벨을 다시 찾는다
	/// </summary>
	/// <param name="price">표시할 아이템 가격 (DB ItemsData의 itemPrice 값, 음수면 0으로 표시)</param>
	public void SetPrice(int price)
	{
		SetVisible(true);
		Initialize();
		if (_priceLabel == null) return;
		_priceLabel.text = Mathf.Max(0, price).ToString();
	}

	/// <summary>
	/// 가격 UI를 숨긴다
	/// </summary>
	public void Hide()
	{
		SetVisible(false);
	}

	/// <summary>
	/// UIDocument 오브젝트를 켜거나 끈다
	/// </summary>
	/// <param name="visible">true면 표시, false면 숨김</param>
	private void SetVisible(bool visible)
	{
		if (_uiDocument == null) return;
		_uiDocument.gameObject.SetActive(visible);
	}
	

}
