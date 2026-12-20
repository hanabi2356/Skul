using UnityEngine;

/// <summary>
/// Player Presenter가 사용하는 SkulStat 조회 창구
/// 직접 파일을 읽지 않고, GameDataRepository가 게임 시작 시 DB에서 읽어 둔 캐시를 그대로 사용한다
/// </summary>
public class SkulDataLoader 
{
	//DB 로드가 끝난 전체 게임 데이터 저장소
	private readonly GameDataRepository _repository;

	/// <summary>
	/// Zenject 생성자 주입으로 저장소를 받는다
	/// </summary>
	/// <param name="repository">ProjectContext에 바인딩된, 로드가 끝난 데이터 저장소</param>
	public SkulDataLoader(GameDataRepository repository)
	{
		_repository = repository;
	}

	/// <summary>
	/// Skul ID로 스탯을 조회한다. 조회 실패 로그는 저장소에서 남긴다
	/// </summary>
	/// <param name="skulID">조회할 Skul ID (예:"1001"</param>
	/// <returns>해당 Skul의 스탯 DTO, 없으면 null</returns>
	public SkulStatDataDTO SkulStatDataLoad(string skulID)
	{
		return _repository.GetSkulStat(skulID);
	}
}
