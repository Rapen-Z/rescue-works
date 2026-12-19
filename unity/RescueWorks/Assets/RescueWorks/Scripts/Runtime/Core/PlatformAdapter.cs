using System;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>
    /// Single seam for platform integration (CrazyGames SDK later). Today it only logs the
    /// real gameplay transitions so a build log shows when a real player starts and stops.
    /// </summary>
    public sealed class PlatformAdapter : MonoBehaviour
    {
        public bool GameplayRunning { get; private set; }
        public int GameplayStarts { get; private set; }

        public void LoadingStart()
        {
            Debug.Log("[Platform] loadingStart");
        }

        public void LoadingStop()
        {
            Debug.Log("[Platform] loadingStop");
        }

        public void GameplayStart()
        {
            if (GameplayRunning)
            {
                return;
            }
            GameplayRunning = true;
            GameplayStarts++;
            Debug.Log("[Platform] gameplayStart #" + GameplayStarts + " t=" + Time.realtimeSinceStartup.ToString("0.00"));
        }

        public void GameplayStop()
        {
            if (!GameplayRunning)
            {
                return;
            }
            GameplayRunning = false;
            Debug.Log("[Platform] gameplayStop");
        }
    }
}
