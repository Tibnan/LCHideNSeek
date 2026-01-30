using LCHideAndSeekMod.Enums;

namespace LCHideAndSeekMod.Core.Configuration
{
    internal class ClientConfiguration
    {
        private bool uiShow;
        private bool displayWarning;
        private bool alwaysShowClock;
        private bool quickRefreshClock;
        private EndGameUIStyle uiStyle;

        //private bool uiShow = true;
        //private bool displayWarning = true;
        //private bool alwaysShowClock = true;
        //private bool quickRefreshClock = true;

        //private EndGameUIStyle uiStyle = EndGameUIStyle.Blue;

        public ClientConfiguration(
            bool uiShow = true,
            bool displayWarning = true,
            bool alwaysShowClock = true,
            bool quickRefreshClock = true,
            EndGameUIStyle uiStyle = EndGameUIStyle.Blue
            )
        {
            this.uiShow = uiShow;
            this.displayWarning = displayWarning;
            this.alwaysShowClock = alwaysShowClock;
            this.quickRefreshClock = quickRefreshClock;
            this.uiStyle = uiStyle;
        }

        public bool UIShow
        {
            get { return this.uiShow; }
            set { this.uiShow = value; }
        }

        public bool DisplayWarning
        {
            get { return this.displayWarning; }
            set { this.displayWarning = value; }
        }

        public bool AlwaysShowClock
        {
            get { return this.alwaysShowClock; }
            set { this.alwaysShowClock = value; }
        }

        public bool QuickRefreshClock
        {
            get { return this.quickRefreshClock; }
            set { this.quickRefreshClock = value; }
        }

        public EndGameUIStyle EndGameUIStyle
        {
            get { return this.uiStyle; }
            set { this.uiStyle = value; }
        }
    }
}
