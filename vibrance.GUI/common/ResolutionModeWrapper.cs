using System;

namespace vibrance.GUI.common
{
    public class ResolutionModeWrapper
    {
        public uint DmPelsWidth { get; set; }
        public uint DmPelsHeight { get; set; }
        public uint DmBitsPerPel { get; set; }
        public uint DmDisplayFrequency { get; set; }
        public uint DmDisplayFixedOutput { get; set; }

        public ResolutionModeWrapper() { }

        public ResolutionModeWrapper(Devmode mode)
        {
            this.DmPelsWidth = mode.dmPelsWidth;
            this.DmPelsHeight = mode.dmPelsHeight;
            this.DmBitsPerPel = mode.dmBitsPerPel;
            this.DmDisplayFrequency = mode.dmDisplayFrequency;
            this.DmDisplayFixedOutput = mode.dmDisplayFixedOutput;
        }

        public override string ToString()
        {
            return String.Format("{0} x {1} @ {3} Hz ({2} bit, {4})", this.DmPelsWidth, this.DmPelsHeight,
                this.DmBitsPerPel, this.DmDisplayFrequency, GetScalingLabel(this.DmDisplayFixedOutput));
        }

        internal static string GetScalingLabel(uint scaling)
        {
            return UiLanguage.Translate(Enum.GetName(typeof(Dmdfo), (Dmdfo)scaling) ?? scaling.ToString());
        }

        public override bool Equals(object obj)
        {
            ResolutionModeWrapper that = null;

            //if the object is of type DEVMODE, it corresponding ResolutionModeWrapper 
            //will be determined and the second check will always pass
            if (obj is Devmode)
            {
                that = new ResolutionModeWrapper((Devmode)obj);
            }
            if (obj is ResolutionModeWrapper || that != null)
            {
                that = that == null ? obj as ResolutionModeWrapper : that;
                if (this.DmPelsWidth == that.DmPelsWidth &&
                    this.DmPelsHeight == that.DmPelsHeight &&
                    this.DmBitsPerPel == that.DmBitsPerPel &&
                    this.DmDisplayFrequency == that.DmDisplayFrequency &&
                    this.DmDisplayFixedOutput == that.DmDisplayFixedOutput)
                {
                    return true;
                }
            }
            return false;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)this.DmPelsWidth;
                hash = hash * 31 + (int)this.DmPelsHeight;
                hash = hash * 31 + (int)this.DmBitsPerPel;
                hash = hash * 31 + (int)this.DmDisplayFrequency;
                hash = hash * 31 + (int)this.DmDisplayFixedOutput;
                return hash;
            }
        }
    }
}
