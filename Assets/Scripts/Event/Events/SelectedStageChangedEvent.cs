using SniperStrategyGame.SceneLoader;

public class SelectedStageChangedEvent
{
    public int StageIndex { get; }
    public SceneNameEnum SelectedSceneName { get; }

    public SelectedStageChangedEvent(int stageIndex, SceneNameEnum selectedSceneName)
    {
        StageIndex = stageIndex;
        SelectedSceneName = selectedSceneName;
    }
}
