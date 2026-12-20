using System.Collections.Generic;
using UnityEngine;
using System.IO;

/// <summary>
/// Enemy Presenter가 사용하는 EnemyStat 조회 창구
/// 직접 파일을 읽지 않고, GameDataRepository가 게임 시작 시 DB에서 읽어 둔 캐시를 그대로 사용한다
/// </summary>
public class EnemyDataLoader
{
	//JSON 캐시 Dictionary 대신 전체 게임 데이터 저장소를 참조한다
	//private Dictionary<string, EnemyStatDataDTO> _statData = new Dictionary<string, EnemyStatDataDTO>();
	private readonly GameDataRepository _repository;

	/// <summary>
	/// Zenject 생성자 주입으로 저장소를 받는다
	/// </summary>
	/// <param name="repository">SceneContext(GameDataInstaller)에 바인딩된, 로드가 끝난 데이터 저장소</param>
	public EnemyDataLoader(GameDataRepository repository)
	{
		_repository = repository;
	}
	/// <summary>
	/// 적 ID로 스탯을 조회한다. 조회 실패 로그는 저장소에 남긴다
	/// </summary>
	/// <param name="enemyID">Presenter의 _enemyID 값 (예: "101", "303")</param>
	/// <returns></returns>
	public EnemyStatDataDTO Get(string enemyID)
	{
		return _repository.GetEnemyStat(enemyID);
	}

	#region 기존 JSON 캐싱 방식
	/*public void EnemyStatDataToCache()
	{
		if(_statData.Count > 0) return;

		string filePath = Path.Combine(Application.streamingAssetsPath, "EnemyStatTable.json");
		if(!File.Exists(filePath))		
		{
			Debug.LogError($"Json 파일 로드 실패 : {filePath}");
			return;
		}

		string json = File.ReadAllText(filePath);
		EnemyStatTableDTO table = JsonUtility.FromJson<EnemyStatTableDTO>(json); //직렬화된 파일을 역직렬화 한다
		if(table == null || table.EnemyStatDataList == null)
		{
			Debug.LogError($"Json 파일 파싱 실패 : {filePath}");
			return;
		}
		foreach(var data in table.EnemyStatDataList)
		{
			if(string.IsNullOrEmpty(data.EnemyID)) //key 존재 여부 검사
			{
				Debug.LogWarning($"EnemyID가 비어있는 데이터 건너뜁니다 : {data.EnemyID}");
				continue;
			}
			if (_statData.ContainsKey(data.EnemyID))
			{
				Debug.LogWarning($"이미 존재하는 EnemyID 데이터 건너뜁니다 : {data.EnemyID}");
				continue;
			}

			_statData.Add(data.EnemyID, data);
			Debug.Log($"EnemyID: {data.EnemyID},{data.EnemyName} 데이터 로드 완료");
		}
	}*/
	#endregion
}
