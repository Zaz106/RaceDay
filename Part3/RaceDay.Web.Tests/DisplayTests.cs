using Microsoft.AspNetCore.Http;
using RaceDay.Web.Infrastructure;

namespace RaceDay.Web.Tests;

/// <summary>Formatting and upload checks shared by every page.</summary>
public class DisplayTests
{
    [Theory]
    [InlineData(1, "1st"), InlineData(2, "2nd"), InlineData(3, "3rd"), InlineData(4, "4th"), InlineData(11, "11th"), InlineData(12, "12th")]
    [InlineData(13, "13th"), InlineData(21, "21st"), InlineData(22, "22nd"), InlineData(47, "47th"), InlineData(101, "101st"), InlineData(111, "111th")]
    public void Jarred_sees_correct_ordinal_positions(int position, string expected) => Assert.Equal(expected, Display.Ordinal(position));

    [Fact]
    public void Jarred_sees_his_position_out_of_the_field() => Assert.Equal("47th of 312 finishers", Display.Position(47, 312));

    [Fact]
    public void Jarred_sees_utc_times_in_south_african_time_and_enters_them_back_as_utc()
    {
        var utc = new DateTime(2026, 6, 1, 4, 0, 0, DateTimeKind.Utc);

        Assert.Equal("Mon 1 Jun 2026, 06:00", Display.DateTimeText(utc));
        Assert.Equal(utc, Display.FromSastToUtc(Display.ToSast(utc)));
    }

    [Theory]
    [InlineData("Confirmed", "status-confirmed"), InlineData("Pending", "status-pending"), InlineData("Cancelled", "status-cancelled")]
    public void Jarred_sees_each_enrolment_status_in_its_own_colour(string status, string css) => Assert.Equal(css, Display.StatusClass(status));

    [Fact]
    public void Jarred_finish_times_show_hours_minutes_and_seconds() => Assert.Equal("1:05:09", Display.FinishTime(new TimeSpan(1, 5, 9)));

    [Theory]
    [InlineData("photo.jpg", 1024, null)]
    [InlineData("photo.WEBP", 1024, null)]
    [InlineData("photo.gif", 1024, "Choose a JPG, PNG or WEBP image.")]
    [InlineData("photo.png", 5 * 1024 * 1024 + 1, "The image must be 5 MB or smaller.")]
    public void Jarred_uploads_are_checked_before_they_reach_the_api(string fileName, long size, string? problem)
    {
        var file = new FormFile(Stream.Null, 0, size, "file", fileName);
        Assert.Equal(problem, ImageRules.Check(file));
    }

    [Fact]
    public void Jarred_must_choose_a_file_only_when_one_is_required()
    {
        Assert.Equal("Choose an image to upload.", ImageRules.Check(null));
        Assert.Null(ImageRules.Check(null, required: false));
    }
}
