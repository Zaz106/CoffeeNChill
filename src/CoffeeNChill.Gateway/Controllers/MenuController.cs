using CoffeeNChill.Gateway.DTOs.Menu;
using CoffeeNChill.Gateway.Interfaces;
using CoffeeNChill.Gateway.Mapping;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeNChill.Gateway.Controllers;

/// <summary>Menu items. Reading is public; changes require an Admin or Staff token.</summary>
[ApiController]
[Route("api/menu")]
[Authorize]
public class MenuController(IFunctionsClient functions) : ControllerBase
{
    /// <summary>Lists every menu item.</summary>
    /// <remarks>Public: no token required.</remarks>
    /// <response code="200">All menu items.</response>
    /// <response code="503">The Functions service is unavailable.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<MenuItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<MenuItemResponse>>> GetAll(CancellationToken ct) =>
        Ok((await functions.GetMenuAsync(ct)).ToResponse());

    /// <summary>Lists the menu items in one category.</summary>
    /// <remarks>Public: no token required.</remarks>
    /// <param name="category">Category name, e.g. <c>Hot Drinks</c>.</param>
    /// <response code="200">Items in the category (empty list if none).</response>
    [HttpGet("category/{category}")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<MenuItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<MenuItemResponse>>> GetByCategory(string category, CancellationToken ct) =>
        Ok((await functions.GetMenuByCategoryAsync(category, ct)).ToResponse());

    /// <summary>Gets a single menu item.</summary>
    /// <remarks>Public: no token required.</remarks>
    /// <param name="category">Category name.</param>
    /// <param name="sku">Item SKU.</param>
    /// <response code="200">The menu item.</response>
    /// <response code="404">No item with that category and SKU.</response>
    [HttpGet("{category}/{sku}")]
    [AllowAnonymous]
    [ProducesResponseType<MenuItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MenuItemResponse>> GetItem(string category, string sku, CancellationToken ct) =>
        Ok((await functions.GetMenuItemAsync(category, sku, ct)).ToResponse());

    /// <summary>Adds a menu item.</summary>
    /// <remarks>Requires the <c>Admin</c> or <c>Staff</c> role.</remarks>
    /// <param name="request">The new item.</param>
    /// <response code="201">Item created; the Location header points to it.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The caller's role may not modify the menu.</response>
    /// <response code="409">An item with this category and SKU already exists.</response>
    [HttpPost]
    [Authorize(Roles = "Admin,Staff")]
    [ProducesResponseType<MenuItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MenuItemResponse>> Create(CreateMenuItemRequest request, CancellationToken ct)
    {
        var created = (await functions.CreateMenuItemAsync(request.ToDownstream(), ct)).ToResponse();
        return CreatedAtAction(nameof(GetItem), new { category = created.Category, sku = created.Sku }, created);
    }

    /// <summary>Updates the name, description, price or availability of an item.</summary>
    /// <remarks>Requires the <c>Admin</c> or <c>Staff</c> role.</remarks>
    /// <param name="category">Category name.</param>
    /// <param name="sku">Item SKU.</param>
    /// <param name="request">The new values.</param>
    /// <response code="200">The updated item.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The caller's role may not modify the menu.</response>
    /// <response code="404">No item with that category and SKU.</response>
    [HttpPut("{category}/{sku}")]
    [Authorize(Roles = "Admin,Staff")]
    [ProducesResponseType<MenuItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MenuItemResponse>> Update(
        string category, string sku, UpdateMenuItemRequest request, CancellationToken ct) =>
        Ok((await functions.UpdateMenuItemAsync(category, sku, request.ToDownstream(), ct)).ToResponse());

    /// <summary>Removes an item from the menu.</summary>
    /// <remarks>Requires the <c>Admin</c> or <c>Staff</c> role.</remarks>
    /// <param name="category">Category name.</param>
    /// <param name="sku">Item SKU.</param>
    /// <response code="204">Item deleted.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The caller's role may not modify the menu.</response>
    /// <response code="404">No item with that category and SKU.</response>
    [HttpDelete("{category}/{sku}")]
    [Authorize(Roles = "Admin,Staff")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string category, string sku, CancellationToken ct)
    {
        await functions.DeleteMenuItemAsync(category, sku, ct);
        return NoContent();
    }
}
