using System;

namespace FrameWork
{
    /// <summary>Draws an Inspector button for an instance method without parameters.</summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = true)]
    public sealed class ButtonAttribute : Attribute
    {
        public string Label { get; }

        public ButtonAttribute(string label = null)
        {
            Label = label;
        }
    }
}
