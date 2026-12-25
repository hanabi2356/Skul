using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// StreamingAssets/GameData.db의 게임 데이터 테이블을 게임 시작 시 한 번에(동기) 읽어 메모리에 캐싱한다
/// 생성자에서 LoadAll()을 실행하므로, 이 객체를 주입받은 시점에는 데이터가 항상 준비되어 있다
/// 이후 조회는 DB에 접근하지 않고 Dictionary에서만 꺼낸다
/// </summary>
public class GameDataRepository 
{
	private const string DbFileName = "GameData.db";
	private const string EnemyStatTableName = "EnemyStatData";
	private const string SkulStatTableName = "SkulStatData";
	private const string ItemTableName = "ItemsData";

	private readonly Dictionary<string, EnemyStatDataDTO> _enemyStats = new Dictionary<string, EnemyStatDataDTO>();
	private readonly Dictionary<string, SkulStatDataDTO> _skulStats = new Dictionary<string, SkulStatDataDTO>();
	private readonly Dictionary<string, ItemDataDTO> _items = new Dictionary<string, ItemDataDTO>();

	private static string DbPath = Path.Combine(Application.streamingAssetsPath, DbFileName);

	/// <summary>
	/// 저장소 생성 시 모든 테이블을 즉시 로드한다
	/// Zenject가 AsSingle로 한 번만 생성하므로 로드도 씬당 한 번만 일어난다
	/// </summary>
	public GameDataRepository()
	{
		LoadAll();
	}

	/// <summary>
	/// 적 ID로 캐시된 적 스탯을 조회한다. 없으면 에러 로그를 남기고 null을 반환한다
	/// </summary>
	/// <param name="enemyId">조회할 적 ID (시트 EnemyStatData의 enemyID 값을 문자열로 변환한 것, 예: "101")</param>
	/// <returns>해당 적의 스탯 DTO, 없으면 null</returns>
	public EnemyStatDataDTO GetEnemyStat(string enemyId)
	{
		if(string.IsNullOrEmpty(enemyId) == false && _enemyStats.TryGetValue(enemyId, out EnemyStatDataDTO data))
		{
			return data;
		}

		Debug.LogError($"[GameDataRepository] EnemyID: {enemyId} 데이터가 존재하지 않습니다");
		return null;
	}

	/// <summary>
	/// Skul ID로 캐시된 Skul 스탯을 조회한다. 없으면 에러 로그를 남기고 null을 반환한다
	/// </summary>
	/// <param name="skulId">조회할 Skul ID (시트 SkulStatData의 id 값을 문자열로 변환한것, 예: "1001"</param>
	/// <returns></returns>
	public SkulStatDataDTO GetSkulStat(string skulId)
	{
		if(string.IsNullOrEmpty(skulId)==false && _skulStats.TryGetValue(skulId, out SkulStatDataDTO data))
		{
			return data;
		}
		Debug.LogError($"[GameDataRepository] SkulID: {skulId} 데이터가 존재하지 않습니다");
		return null;
	}
	/// <summary>
	/// 아이템 ID로 캐시된 아이템 데이터를 조회한다. 없으면 에러 로그를 남기고 null을 반환한다
	/// </summary>
	/// <param name="itemId">조회할 아이템 ID (시트 ItemsData의 itemID 값을 문자열로 변환한 것, 예: "1")</param>
	/// <returns>해당 아이템의 DTO, 없으면 null</returns>
	public ItemDataDTO GetItemData(string itemId)
	{
		if(string.IsNullOrEmpty(itemId) == false && _items.TryGetValue(itemId, out ItemDataDTO data))
		{
			return data;
		}
		Debug.LogError($"[GameDataRepository] ItemId: {itemId} 데이터가 존재하지 않습니다");
		return null;
	}
	/// <summary>
	/// DB 연결을 한 번 열고 모든 테이블을 차례로 읽어 캐시에 올린다
	/// DB 파일이 없거나 읽기 중 오류가 나면 에러 로그만 남기고 게임은 게속 진행된다 (조회 시 null 반환)
	/// 테이블이 늘어나면 using 블록 안에 LoadXXX(connection) 호출을 한 줄씩 추가한다
	/// </summary>
	private void LoadAll()
	{
		if(File.Exists(DbPath) == false)
		{
			Debug.LogError($"[GameDataRepository] DB 파일이 없습니다: {DbPath}");
			return;
		}

		try
		{
			SQLitePCL.Batteries_V2.Init();

			using(SqliteConnection connection = new SqliteConnection($"Data Source = {DbPath};Mode=ReadOnly;Pooling=False"))
			{
				connection.Open();
				LoadEnemyStats(connection);
				LoadSkulStats(connection);
				LoadItemData(connection);
			}

			Debug.Log($"[GameDataRepository] 로드 완료 - EnemyStat{_enemyStats.Count}건, SkulStat{_skulStats.Count}건, ItemData{_items.Count}건");
		}
		catch(Exception e)
		{
			Debug.LogError($"[GameDataRepository] GameData.db 로드 실패 : {e.Message}");
			Debug.LogException(e);
		}
	}

	/// <summary>
	/// EnemyStatData 테이블의 모든 행을 읽어 EnemyStatDataDTO로 변환한 뒤 적 ID를 키로 캐싱한다
	/// 컬럼은 시트 헤더 이름으로 찾으며, DB의 int ID는 기존 DTO·프리팹 규칙에 맞춰 문자열로 저장한다
	/// </summary>
	/// <param name="connection">LoadAll에서 열어 둔 읽기 전용 SQLite 연결</param>
	private void LoadEnemyStats(SqliteConnection connection)
	{
		using (SqliteCommand command = connection.CreateCommand())
		{
			command.CommandText = $"SELECT * FROM \"{EnemyStatTableName}\";";

			using (SqliteDataReader reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					EnemyStatDataDTO data = new EnemyStatDataDTO
					{
						EnemyID = reader.GetInt32(reader.GetOrdinal("enemyID")).ToString(),
						EnemyName = reader.GetString(reader.GetOrdinal("name")),
						EnemyRarity = reader.GetString(reader.GetOrdinal("enemyRarity")),
						MaxHP = reader.GetInt32(reader.GetOrdinal("maxHP")),
						AttackType = reader.GetString(reader.GetOrdinal("attackType")),
						AttackPower = reader.GetFloat(reader.GetOrdinal("attackPower")),
						AttackSpeed = reader.GetFloat(reader.GetOrdinal("attackSpeed")),
						AttackCoolTime = reader.GetFloat(reader.GetOrdinal("attackCoolTime")),
						AttackRange = reader.GetFloat(reader.GetOrdinal("attackRange")),
						DetectedRange = reader.GetFloat(reader.GetOrdinal("detectedRange")),
						MoveSpeed = reader.GetFloat(reader.GetOrdinal("moveSpeed")),
						DropGold = reader.GetInt32(reader.GetOrdinal("dropGold"))
					};
					_enemyStats[data.EnemyID] = data;
				}
			}
		}
	}

	/// <summary>
	/// 수정
	/// SkulStatData 테이블의 모든 행을 읽어 SkulStatDataDTO로 변환한 뒤 Skul ID를 키로 캐싱한다
	/// 컬럼은 시트 헤더 이름으로 찾으며, DB의 int ID는 EnemyStat과 동일하게 문자열로 저장한다
	/// </summary>
	/// <param name="connection">LoadAll에서 열어 둔 읽기 전용 SQLite 연결</param>
	private void LoadSkulStats(SqliteConnection connection)
	{
		using (SqliteCommand command = connection.CreateCommand())
		{
			command.CommandText = $"SELECT * FROM \"{SkulStatTableName}\";";

			using (SqliteDataReader reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					SkulStatDataDTO data = new SkulStatDataDTO
					{
						ID = reader.GetInt32(reader.GetOrdinal("id")).ToString(),
						Name = reader.GetString(reader.GetOrdinal("name")),
						SkulType = reader.GetString(reader.GetOrdinal("type")),
						Rarity = reader.GetString(reader.GetOrdinal("rarity")),
						TakeDamageMultiply = reader.GetFloat(reader.GetOrdinal("takeDamageMultiply")),
						PhysicalAttack = reader.GetFloat(reader.GetOrdinal("physicalAttack")),
						MagicAttack = reader.GetFloat(reader.GetOrdinal("magicAttack")),
						AttackSpeed = reader.GetFloat(reader.GetOrdinal("attackSpeed")),
						MoveSpeed = reader.GetFloat(reader.GetOrdinal("moveSpeed")),
						ConcentrationSpeed = reader.GetFloat(reader.GetOrdinal("concentrationSpeed")),
						SkillCoolDownSpeed = reader.GetFloat(reader.GetOrdinal("skillCoolDownSpeed")),
						SwapCoolDownSpeed = reader.GetFloat(reader.GetOrdinal("swapCoolDownSpeed")),
						QuintessenceCoolDownSpeed = reader.GetFloat(reader.GetOrdinal("quintessenceCoolDownSpeed")),
						CriticalProbablility = reader.GetFloat(reader.GetOrdinal("criticalProbability")),
						CriticalDamageMultiply = reader.GetFloat(reader.GetOrdinal("criticalDamageMultiply")),
						JumpMaxCount = reader.GetInt32(reader.GetOrdinal("jumpMaxCount")),
						DashMaxCount = reader.GetInt32(reader.GetOrdinal("dashMaxCount"))
					};
					_skulStats[data.ID] = data;
				}
			}
		}
	}

	/// <summary>
	/// ItemData 테이블의 모든 행을 읽어 ItemDataDTO로 변환한 뒤 아이템 ID를 키로 캐싱한다
	/// DB의 int ID는 ItemData 에셋의 ItemID(string)와 비교할 수 있도록 문자열로 저장한다
	/// </summary>
	/// <param name="connection">LoadAll에서 열어 둔 읽기 전용 SQLite 연결</param>
	private void LoadItemData(SqliteConnection connection)
	{
		using (SqliteCommand command = connection.CreateCommand())
		{
			command.CommandText = $"SELECT * FROM \"{ItemTableName}\";";

			using (SqliteDataReader reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					ItemDataDTO data = new ItemDataDTO
					{
						ItemID = reader.GetInt32(reader.GetOrdinal("itemID")).ToString(),
						ItemName = reader.GetString(reader.GetOrdinal("itemName")),
						ItemRarity = reader.GetString(reader.GetOrdinal("itemRarity")),
						ItemPrice = reader.GetInt32(reader.GetOrdinal("itemPrice"))
					};

					_items[data.ItemID] = data;
				}
				
			}
		}
	}
	
}
