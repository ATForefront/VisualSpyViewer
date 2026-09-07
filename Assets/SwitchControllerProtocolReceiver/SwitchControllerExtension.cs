#nullable enable
namespace SwitchControllerVisualizer
{
    public class SwitchControllerExtension : IExtensionControllerState
    {
        public bool Home;
        public bool Capture;
        public bool C;
        public bool GL;
        public bool GR;
        public bool IsSwitch2Pro;
    }
    public class SwitchJoyConExtension : IExtensionControllerState
    {
        public bool RightJoyconSR;
        public bool RightJoyconSL;
        public bool LeftJoyconSR;
        public bool LeftJoyconSL;
    }

}
