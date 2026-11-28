namespace A5Soft.CARMA.Application.Navigation.Actions.Model
{
    /// <summary>
    /// The base of every action declaration. Not derived from directly: derive from <see cref="EntityActions{TEntity}"/>,
    /// <see cref="RowActions{TRow}"/>, <see cref="ListActions{TQueryUseCase, TRow}"/> or
    /// <see cref="RowDescription{TRow}"/>. The startup scan finds the declarations in the app's assemblies and the
    /// plugin libraries and builds the <see cref="ActionCatalog"/>.
    /// </summary>
    /// <remarks>
    /// <para>Declarations belong in the assembly with the use cases (shared by every UI), never in a GUI assembly or a
    /// plugin's UI companion (refused there).</para>
    /// <para>A declaration has a public parameterless constructor; it is created once, at startup, and holds no
    /// state.</para>
    /// </remarks>
    public abstract class ActionDeclarationBase
    {
        private protected ActionDeclarationBase() { }

        internal abstract void Collect(ActionCollector collector);
    }
}
