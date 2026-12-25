using System;

/// <summary>
/// 적의 공격 방식 (기존 EnemyStatData.cs에서 이동)
/// EnemyStatModel이 DB의 attackType 문자열을 이 enum으로 변환해 사용한다
/// </summary>
public enum AttackType
{
	Melee,
	Range,
}

/// <summary>
/// GameData.db의 EnemyStatData 테이블 한 행을 담는 데이터 클래스
/// </summary>
[Serializable]
public class EnemyStatDataDTO
{
    public string EnemyID;
	public string EnemyName;
    public string EnemyRarity;
    public int MaxHP;
    public string AttackType;
    public float AttackPower;
    public float AttackSpeed;
    public float AttackCoolTime;
    public float AttackRange;
    public float DetectedRange;
    public float MoveSpeed;
	public int DropGold;
        

}


