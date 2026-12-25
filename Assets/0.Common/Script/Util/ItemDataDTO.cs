using System;
using UnityEngine;

/// <summary>
/// GameData.db의 ItemData 테이블 한 행을 단는 데이터 클래스
/// Sprite와 Prefab은 DB에 없으므로 ItemData 에셋에서 가져온다
/// </summary>
[Serializable]
public class ItemDataDTO 
{
	public string ItemID;
	public string ItemName;
	public string ItemRarity;
	public int ItemPrice;
}
