using A5Soft.CARMA.Domain;
using System;

namespace A5Soft.CARMA.Application.Navigation
{
    /// <summary>
    /// What to open, typed: the use case, the scope's form for it, how it opens and what it opens with. Made by the
    /// actions (<see cref="Actions.ActionOutcome.Navigation"/>) and by the app (the main menu, links); the GUI turns it
    /// into its own navigation through one entry point, e.g. a Blazor route
    /// (<c>/invoices/{Reference.DomainEntityKey}?mode=copy</c>) or a WinForms form's constructor.
    /// </summary>
    /// <remarks>Which parameters a form accepts is a convention between the use case and its forms: the framework
    /// passes the reference and the argument through as they are.</remarks>
    public sealed class NavigationRequest
    {
        /// <summary>
        /// Creates a request.
        /// </summary>
        /// <param name="useCaseType">the use case interface to open</param>
        /// <param name="formType">the scope's form for it (<see cref="IFormResolver"/>)</param>
        /// <param name="isDialog">whether the form is a dialog</param>
        /// <param name="mode">how the form opens</param>
        /// <param name="reference">the entity it opens with: required by <see cref="NavigationMode.Edit"/>,
        /// <see cref="NavigationMode.Copy"/> and <see cref="NavigationMode.CreateFor"/>, none for
        /// <see cref="NavigationMode.New"/></param>
        /// <param name="argument">an additional argument, e.g. report criteria; null for none</param>
        /// <exception cref="ArgumentException">the mode does not fit the reference</exception>
        public NavigationRequest(Type useCaseType, Type formType, bool isDialog = false,
            NavigationMode mode = NavigationMode.New, IDomainEntityReference reference = null, object argument = null)
        {
            UseCaseType = useCaseType ?? throw new ArgumentNullException(nameof(useCaseType));
            FormType = formType ?? throw new ArgumentNullException(nameof(formType));
            if (mode == NavigationMode.New && null != reference) throw new ArgumentException(
                "A new entity's form opens with no reference.", nameof(reference));
            if (mode != NavigationMode.New && null == reference) throw new ArgumentException(
                $"Mode {mode} needs a reference.", nameof(reference));

            IsDialog = isDialog;
            Mode = mode;
            Reference = reference;
            Argument = argument;
        }


        /// <summary>Gets the use case interface to open.</summary>
        public Type UseCaseType { get; }

        /// <summary>Gets the form, page or dialog to create.</summary>
        public Type FormType { get; }

        /// <summary>Gets whether the form is a dialog.</summary>
        public bool IsDialog { get; }

        /// <summary>Gets how the form opens.</summary>
        public NavigationMode Mode { get; }

        /// <summary>Gets the entity the form opens with, e.g. a <c>DomainEntityIdentity&lt;Invoice&gt;</c>; null for
        /// <see cref="NavigationMode.New"/>.</summary>
        public IDomainEntityReference Reference { get; }

        /// <summary>Gets the additional argument; null for none.</summary>
        public object Argument { get; }


        /// <inheritdoc />
        public override string ToString() => $"{Mode} {UseCaseType.Name} in {FormType.Name}" +
            $"{(null == Reference ? string.Empty : $" for {Reference.DomainEntityType.Name} {Reference.DomainEntityKey}")}";
    }
}
