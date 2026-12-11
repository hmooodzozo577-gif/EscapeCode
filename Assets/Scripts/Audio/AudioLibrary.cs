using System;
using UnityEngine;

namespace EscapeCode
{
    public enum Sfx
    {
        UIHover,
        UIClick,
        UIBack,
        Footstep,
        ChipCollect,
        CratePush,
        PlateOn,
        PlateOff,
        GateOpen,
        GateClose,
        DroneAlert,
        TimerWarning,
        Failure,
        LevelComplete,
        Victory,
        Pause
    }

    public enum Music
    {
        None,
        Menu,
        Gameplay,
        Victory
    }

    /// <summary>All audio clip references (filled in by the editor ProjectBuilder).</summary>
    [Serializable]
    public class AudioLibrary
    {
        public AudioClip uiHover, uiClick, uiBack, footstep, chipCollect, cratePush, plateOn, plateOff;
        public AudioClip gateOpen, gateClose, droneHum, droneAlert, timerWarning, failure, levelComplete;
        public AudioClip victoryJingle, pause;
        public AudioClip musicMenu, musicGameplay, musicVictory;

        public AudioClip Get(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.UIHover: return uiHover;
                case Sfx.UIClick: return uiClick;
                case Sfx.UIBack: return uiBack;
                case Sfx.Footstep: return footstep;
                case Sfx.ChipCollect: return chipCollect;
                case Sfx.CratePush: return cratePush;
                case Sfx.PlateOn: return plateOn;
                case Sfx.PlateOff: return plateOff;
                case Sfx.GateOpen: return gateOpen;
                case Sfx.GateClose: return gateClose;
                case Sfx.DroneAlert: return droneAlert;
                case Sfx.TimerWarning: return timerWarning;
                case Sfx.Failure: return failure;
                case Sfx.LevelComplete: return levelComplete;
                case Sfx.Victory: return victoryJingle;
                case Sfx.Pause: return pause;
                default: return null;
            }
        }

        public AudioClip Get(Music music)
        {
            switch (music)
            {
                case Music.Menu: return musicMenu;
                case Music.Gameplay: return musicGameplay;
                case Music.Victory: return musicVictory;
                default: return null;
            }
        }
    }
}
