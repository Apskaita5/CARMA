using System;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// No sample of a type can be created.
    /// </summary>
    internal sealed class CannotSampleException : Exception
    {
        private const string FieldRemedy = ": give a sample factory (ConventionOptions.Samples), or excuse the type " +
            "(a domain object's field: mark it [NotStored] if it holds no stored state)";

        public CannotSampleException(string message)
            : base(message.Contains("(ConventionOptions.Samples)") || message.Contains("nests too deep")
                ? message : message + FieldRemedy)
        { }
    }
}
