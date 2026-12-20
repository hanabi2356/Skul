using Zenject;

/// <summary>
/// SceneContext에 등록. 게임 데이터 저장소 (GameDataRepository)를 씬 전체 (Player/Enemy/Item)에 공유한다
/// </summary>
public class GameDataInstaller : MonoInstaller
{
	public override void InstallBindings()
	{
		Container.Bind<GameDataRepository>().AsSingle().NonLazy();
	}
}
