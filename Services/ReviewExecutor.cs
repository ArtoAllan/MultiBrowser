using System;
using System.Threading.Tasks;
using PuppeteerSharp;
using PuppeteerSharp.Input;
using MultiBrowser.Models.Campaigns;
using System.Linq;
using System.Collections.Generic;

namespace MultiBrowser.Services;

public class ReviewExecutor
{
    private readonly BrowserService _browserService;
    private readonly bool _dryRun;

    // Selector Strategy: prioritized list of selectors for robustness
    private static readonly string[] CookieSelectors = new[] { "#onetrust-accept-btn-handler", "button#onetrust-accept-btn-handler", "[id*='onetrust-accept']" };
    private static readonly string[] ReviewTitleSelectors = new[] { "input[name='reviewTitle']", "[data-testid='review-title-field']" };
    private static readonly string[] ReviewTextSelectors = new[] { "textarea[name='reviewBodyText']", "[data-testid='review-text-field']" };
    private static readonly string[] SubmitSelectors = new[] { "button[type='submit']", "[data-testid='submit-review-button']" };

    public ReviewExecutor(BrowserService browserService, bool dryRun = true)
    {
        _browserService = browserService;
        _dryRun = dryRun;
    }

    private static readonly Random _rnd = new();

    public async Task ExecuteReview(string url, ReviewItem review)
    {
        try { System.IO.File.AppendAllText("debug_bot.txt", $"[{DateTime.Now}] ExecuteReview started for: {url}\n"); } catch {}

        // 1. Get the browser page
        var pages = await _browserService.GetPagesAsync();
        
        try { System.IO.File.AppendAllText("debug_bot.txt", $"[{DateTime.Now}] Pages count: {pages?.Length ?? 0}\n"); } catch {}

        if (pages == null || !pages.Any())
        {
            throw new Exception("No browser pages open. Please launch a profile first.");
        }

        var page = pages.First();
        
        // 2. Human "Thinking" before starting
        await Task.Delay(_rnd.Next(1500, 3000));

        // 3. Navigate with human-like hesitation
        await page.GoToAsync(url);
        await Task.Delay(_rnd.Next(3000, 6000)); // Wait for page load and "reading"

        // 4. Handle Cookies
        await TryClick(page, CookieSelectors, "Cookie Banner");
        await Task.Delay(_rnd.Next(1000, 2000));

        // 5. Select Stars (Crucial Step)
        await SelectStars(page, review.StartRating);
        await Task.Delay(_rnd.Next(1500, 3000)); // Pause after clicking stars

        // 6. Fill Form with variable typing speed
        await TypeText(page, ReviewTextSelectors, review.Content);
        await Task.Delay(_rnd.Next(1000, 2500)); // Think between text blocks
        
        await TypeText(page, ReviewTitleSelectors, review.Title);
        await Task.Delay(_rnd.Next(1000, 2000));

        // 7. Submit (or Dry Run)
        if (_dryRun)
        {
            await HighlightElement(page, SubmitSelectors);
            System.Windows.MessageBox.Show("DRY RUN: Form filled.\n\nPlease inspect the browser to see if everything looks correct.\n\nThe bot STOPPED before clicking 'Submit'.", "Safety Stop");
        }
        else
        {
            await Task.Delay(_rnd.Next(2000, 4000)); // Final hesitation
            await TryClick(page, SubmitSelectors, "Submit Button");
        }
    }

    private async Task SelectStars(IPage page, int rating)
    {
        var starSelectors = new[] 
        { 
            $"button[data-star-rating='{rating}']", 
            $"label[title='{rating} stars']",
            $"img[alt='{rating} stars']"
        };

        bool clicked = false;
        foreach (var selector in starSelectors)
        {
            try 
            {
                var el = await page.QuerySelectorAsync(selector);
                if (el != null)
                {
                    // Move mouse slightly "towards" the star? (Maybe later)
                    await el.ClickAsync();
                    clicked = true;
                    break;
                }
            }
            catch {}
        }

        if (!clicked)
        {
            Console.WriteLine("Warning: Could not auto-click stars.");
        }
    }

    private async Task TypeText(IPage page, string[] selectors, string text)
    {
        foreach (var selector in selectors)
        {
            try
            {
                var element = await page.WaitForSelectorAsync(selector, new WaitForSelectorOptions { Timeout = 2000 });
                if (element != null)
                {
                    // Scroll to element first (human-like)
                    await element.EvaluateFunctionAsync("e => e.scrollIntoView({behavior: 'smooth', block: 'center'})");
                    await Task.Delay(_rnd.Next(500, 1000));

                    // Type with randomized character delays
                    foreach (char c in text)
                    {
                        await page.Keyboard.TypeAsync(c.ToString());
                        await Task.Delay(_rnd.Next(50, 150)); // Variable typing speed
                        if (_rnd.Next(0, 50) == 0) await Task.Delay(_rnd.Next(100, 400)); // Occasional "thinking" pause
                    }
                    return;
                }
            }
            catch {}
        }
    }

    private async Task TryClick(IPage page, string[] selectors, string elementName)
    {
        foreach (var selector in selectors)
        {
            try
            {
                var element = await page.QuerySelectorAsync(selector);
                if (element != null && await element.IsIntersectingViewportAsync())
                {
                    // Hover first
                    await element.HoverAsync();
                    await Task.Delay(_rnd.Next(300, 800));
                    
                    await element.ClickAsync();
                    return;
                }
            }
            catch {}
        }
    }

    private async Task HighlightElement(IPage page, string[] selectors)
    {
        // Purely visual helper for Dry Run
        foreach (var selector in selectors)
        {
            try
            {
                var element = await page.QuerySelectorAsync(selector);
                if (element != null)
                {
                    await page.EvaluateFunctionAsync("e => e.style.border = '5px solid red'", element);
                    return;
                }
            }
            catch {}
        }
    }
}
