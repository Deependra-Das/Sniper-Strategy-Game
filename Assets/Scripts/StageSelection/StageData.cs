using SniperStrategyGame.SceneLoader;

namespace SniperStrategyGame.StageSelection
{
    [System.Serializable]
    public class StageData
    {
        public StageTypeEnum stageType;
        public SceneNameEnum sceneName;
        public string stageName;
        public int totalEnemyCount;
        public int guardEnemyCount;
        public int patrolEnemyCount;
        public int shieldEnemyCount;
    }
}