using System.ComponentModel.DataAnnotations;
using RaceDay.Api.Contracts;
namespace RaceDay.Tests;
public class ValidationTests
{
    [Theory]
    [InlineData("00:00:00", 1, 10, false)]
    [InlineData("1.00:00:00", 1, 10, false)]
    [InlineData("00:45:00", 11, 10, false)]
    [InlineData("00:45:00", 1, 10, true)]
    public void Jarred_validates_finish_time_and_position(string time, int position, int total, bool valid)
    {
        var request = new ResultRequest(TimeSpan.Parse(time), position, total);
        Assert.Equal(valid, Validator.TryValidateObject(request, new(request), [], true));
    }
    [Theory]
    [InlineData(18, 20, true)]
    [InlineData(21, 20, false)]

    public void Jarred_validates_category_age_bounds(int min, int max, bool valid)
    {
        var request = new CategoryRequest("Open", min, max, 10);
        Assert.Equal(valid, Validator.TryValidateObject(request, new(request), [], true));
    }
}

