using System.Security.Claims;
using AutoElite.Client.Api.Models;

namespace AutoElite.Web.Authentication;

/// <summary>
/// Tells whether the signed-in user may take an action that the school allows or forbids for each role, so that the
/// site shows only the buttons that work for them. The API checks the same on every request.
/// </summary>
public static class Permissions
{
    /// <summary>Tells whether the user may take an action.</summary>
    /// <param name="user">The signed-in user.</param>
    /// <param name="permission">The action.</param>
    /// <returns>Whether the user is an administrator, who may do everything, or the school allows the action to them.</returns>
    public static bool Holds(this ClaimsPrincipal user, Permission permission) =>
        user.IsInRole(WebRoles.Administrator) || user.HasClaim(WebClaims.Permission, permission.ToString());
}
