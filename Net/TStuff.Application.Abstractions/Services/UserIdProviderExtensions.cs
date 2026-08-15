using TStuff.Domain.Exceptions;

namespace TStuff.Application.Abstractions.Services
{
    public static class UserIdProviderExtensions
    {
        /// <summary>
        /// Returns the id of the current user, or throws when there is no authenticated user.
        /// </summary>
        /// <remarks>
        /// <see cref="IUserIdProvider.GetUserId"/> returns null when nobody is authenticated, so
        /// "no user" and "this user's id" share a representation. Authorization code must never
        /// carry that null into an ownership comparison: <c>OwnerId == null</c> matches every
        /// entity that has no owner, which turns an absent identity into a successful match.
        /// Use this method wherever an identity is required rather than optional.
        /// A blank id is treated the same as a missing one.
        /// </remarks>
        /// <exception cref="NotAuthorizedException">There is no authenticated user.</exception>
        public static string GetRequiredUserId(this IUserIdProvider userIdProvider)
        {
            ArgumentNullException.ThrowIfNull(userIdProvider);

            var userId = userIdProvider.GetUserId();

            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new NotAuthorizedException("This operation requires an authenticated user, but none is available.");
            }

            return userId;
        }
    }
}
