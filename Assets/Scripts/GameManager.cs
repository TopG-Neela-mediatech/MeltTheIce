using System;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace tmkoc.melttheice
{
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private SoundManager soundManager;
        [SerializeField] private MeltMissionController missionController;
        private static GameManager instance;

        public static GameManager Instance { get { return instance; } }
        public LevelManager LevelManager { get { return levelManager; } }
        public SoundManager SoundManager { get { return soundManager; } }
        public MeltMissionController MissionController { get { return missionController; } }

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
            Screen.orientation = ScreenOrientation.Portrait;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        #region Events
        public event Action OnLevelWin;
        public event Action OnLevelLose;
        public event Action OnLevelStart;
        public event Action OnLevelReset;
        public void InvokeLevelReset() => OnLevelReset?.Invoke();
        public void InvokeLevelStart() => OnLevelStart?.Invoke();
        public void InvokeLevelWin() => OnLevelWin?.Invoke();
        public void InvokeLevelLose() => OnLevelLose?.Invoke();
        #endregion
    }
}
