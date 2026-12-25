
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

}
