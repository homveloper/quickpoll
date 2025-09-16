using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QuickPoll.Core.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace QuickPoll.Web.Pages;

public class CreateModel : PageModel
{
    private readonly IPollService _pollService;

    public CreateModel(IPollService pollService)
    {
        _pollService = pollService;
    }

    [BindProperty]
    [Required(ErrorMessage = "Poll title is required")]
    [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
    public string Title { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "At least 2 options are required")]
    [MinLength(2, ErrorMessage = "At least 2 options are required")]
    public List<string> Options { get; set; } = new();

    public void OnGet()
    {
        // Initialize with empty options
        Options = new List<string> { "", "" };
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Remove empty options
        Options = Options.Where(o => !string.IsNullOrWhiteSpace(o)).Select(o => o.Trim()).ToList();

        // Validate we have at least 2 options
        if (Options.Count < 2)
        {
            ModelState.AddModelError(nameof(Options), "At least 2 options are required");
        }

        // Validate no duplicate options
        if (Options.Count != Options.Distinct().Count())
        {
            ModelState.AddModelError(nameof(Options), "Options cannot be duplicate");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var pollId = await _pollService.CreatePollAsync(Title, Options);
            return RedirectToPage("/Poll", new { id = pollId });
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
        catch (Exception)
        {
            ModelState.AddModelError(string.Empty, "An error occurred while creating the poll. Please try again.");
            return Page();
        }
    }
}