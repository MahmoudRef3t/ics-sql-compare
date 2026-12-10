using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Script
{
    /// <summary>One runnable (or explicitly manual) statement in the generated script.</summary>
    public sealed class ScriptStatement
    {
        public int Order { get; set; }

        public ExecutionPhase Phase { get; set; }

        public string Sql { get; set; }

        public string Description { get; set; }

        public ObjectKey? Object { get; set; }

        /// <summary>Drops data or objects; the UI warns before this one runs.</summary>
        public bool IsDestructive { get; set; }

        /// <summary>Cannot be scripted safely; rendered as a comment for a human to handle.</summary>
        public bool IsManual { get; set; }

        public bool IsSelected { get; set; } = true;

        public override string ToString()
        {
            return Phase + " #" + Order + ": " + Description;
        }
    }
}
