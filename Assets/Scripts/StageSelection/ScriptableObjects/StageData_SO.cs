using SniperStrategyGame.StageSelection;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StageData_SO", menuName = "ScriptableObjects/StageData_SO")]
public class StageData_SO : ScriptableObject
{
    public List<StageData> stageDataList;
}
