namespace A5Soft.CARMA.Domain.Internal
{
    interface IChildInternal : IChild
    {
        void SetParent(IDomainObject parent, string parentPropertyName);

        /// <summary>
        /// Marks the child as removed from the list holding it (deleted), or as put back.
        /// </summary>
        /// <param name="removed">true if removed, false if put back</param>
        void SetRemoved(bool removed);
    }
}
