using ContentPlanner.Web.Models;

namespace ContentPlanner.Web.Data;

/// <summary>
/// Fills an empty database with three fictional clients and a month of posts in every workflow
/// state, so the app is worth looking at the first time it runs. Dates are relative to "today".
/// </summary>
public static class SeedData
{
    public static void EnsureSeeded(AppDbContext db, DateTime now)
    {
        if (db.Clients.Any()) return;

        var bistro = new Client { Name = "Harbour Street Bistro", ContactName = "Thandi Mokoena", ContactEmail = "thandi@example.com", Colour = "#c2410c" };
        var gym = new Client { Name = "Ironbark Fitness", ContactName = "Pieter van Wyk", ContactEmail = "pieter@example.com", Colour = "#165a46" };
        var florist = new Client { Name = "Willow & Wren Florist", ContactName = "Ayesha Patel", ContactEmail = "ayesha@example.com", Colour = "#7c3aed" };
        db.Clients.AddRange(bistro, gym, florist);

        var today = now.Date;
        DateTime At(int dayOffset, int hour, int minute = 0) => today.AddDays(dayOffset).AddHours(hour).AddMinutes(minute);

        Post P(Client c, Platform pl, int day, int hour, string title, string caption, string? tags, PostStatus status, string? brief = null) =>
            new() { Client = c, Platform = pl, ScheduledFor = At(day, hour), Title = title, Caption = caption, Hashtags = tags, Status = status, VisualBrief = brief };

        var posts = new List<Post>
        {
            // Already out
            P(bistro, Platform.Instagram, -9, 11, "Winter menu launch", "Our winter menu is here: slow-cooked oxtail, butternut soup and malva pudding that tastes like Sunday at Gran's. Book a table this week.", "#winterMenu #CapeTownEats #comfortfood", PostStatus.Published, "Overhead flat-lay of the three dishes on the dark wood table."),
            P(gym, Platform.Facebook, -6, 7, "6am bootcamp results", "Six weeks, 24 members, one very tired coach. Proud of everyone who showed up in the dark and the cold.", "#Bootcamp #IronbarkFitness", PostStatus.Published),
            P(florist, Platform.Instagram, -3, 9, "Behind the bench", "Every bouquet starts as a bucket of stems and a cup of rooibos. Here's how Friday's wedding arch came together.", "#florist #weddingflowers #behindthescenes", PostStatus.Published, "Time-lapse reel of the arch build."),

            // Approved, waiting to go out
            P(bistro, Platform.Instagram, 1, 12, "Live jazz night", "Live jazz from 7pm with the Lungile Trio. No cover charge, just good food and good music.", "#LiveMusic #FridayNight", PostStatus.Approved, "Photo of the trio from last month, warm lighting."),
            P(gym, Platform.TikTok, 2, 17, "Deadlift form check", "Three mistakes we see every week on the deadlift, and the one cue that fixes all of them.", "#gymtok #deadlift #formcheck", PostStatus.Approved, "Coach Pieter talking to camera, side-angle demo."),

            // With the client right now
            P(bistro, Platform.Facebook, 3, 10, "Sunday lunch bookings", "Sunday lunch is back: three courses, a glass of bubbly on arrival and a little posy to take home. Limited tables.", "#SundayLunch", PostStatus.InReview, "Table set for lunch with a posy from Willow & Wren."),
            P(gym, Platform.Instagram, 4, 6, "New member special", "Join before the end of the month and your first two weeks are on us. No contracts, no catch.", "#JoinTheTribe #fitness", PostStatus.InReview),
            P(florist, Platform.Facebook, 5, 8, "Workshop announcement", "Learn to build a hand-tied bouquet in our two-hour Saturday workshop. All flowers included, coffee too.", "#flowerworkshop #weekendplans", PostStatus.InReview, "Close-up of hands tying a bouquet."),

            // Client asked for changes
            P(gym, Platform.LinkedIn, 6, 9, "Corporate wellness", "Healthy teams take fewer sick days. Ironbark now runs on-site lunchtime sessions for businesses in the CBD.", "#CorporateWellness", PostStatus.ChangesRequested),

            // Still being written
            P(bistro, Platform.TikTok, 8, 18, "Chef's knife skills", "How Chef Sipho preps 40 onions in under ten minutes (do not try this at home).", "#chefsoftiktok #kitchenlife", PostStatus.Draft, "Fast-cut reel, overhead angle."),
            P(florist, Platform.Instagram, 10, 9, "Spring preview", "First proteas of the season just landed. Here's a sneak peek at what's coming to the shop.", "#proteas #spring", PostStatus.Draft),
            P(gym, Platform.X, 12, 12, "Holiday hours", "Holiday hours: we're open 7am to 12pm on public holidays. Come burn off that braai.", null, PostStatus.Draft),
            P(bistro, Platform.Instagram, 15, 11, "Staff spotlight", "Meet Nomsa, who has kept our regulars' coffee orders in her head for eight years.", "#MeetTheTeam", PostStatus.Draft),
        };
        db.Posts.AddRange(posts);

        var changes = posts.Single(p => p.Status == PostStatus.ChangesRequested);
        changes.Comments.Add(new PostComment
        {
            Author = CommentAuthor.Client,
            Text = "Can we mention that the first session is free for companies with more than 20 staff? And maybe lose the sick days line, it sounds a bit negative.",
            CreatedAt = now.AddHours(-20),
        });

        db.SaveChanges();
    }
}
