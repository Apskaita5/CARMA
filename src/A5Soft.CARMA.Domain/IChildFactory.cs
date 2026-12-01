namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// Implement to enable <see cref="DomainBindingList{TChild}"/> to add new child items without inheritance,
    /// 'see <see cref="DomainBindingList{TChild}.ChildFactory"/>.
    /// </summary>
    /// <typeparam name="TChild">a type of the child items that the factory can create</typeparam>
    public interface IChildFactory<TChild>
    {
        /// <summary>
        /// creates a new child item
        /// </summary>
        /// <param name="parent">a parent of the list (if any)</param>
        /// <param name="context">the app execution context of the list, for the new child</param>
        TChild CreateNew(IDomainObject parent, IDomainContext context);
    }
}
