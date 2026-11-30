using BearNecessities.Application.Exceptions;
using BearNecessities.Application.Services.Places;
using BearNecessities.Application.UseCases.Places.UpdatePlace;
using FluentAssertions;

namespace BearNecessities.Application.Tests.Services;

public class OpeningHoursRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Mo-Fr 09:00-18:00; Sa 10:00-14:00")]
    [InlineData("24/7")]
    [InlineData("Tu-Su 18:00-02:00")]
    public void FindError_AcceptsEmptyAndReadableHours(string? openingHours) =>
        OpeningHoursRules.FindError(openingHours).Should().BeNull();

    [Theory]
    [InlineData("open most days")]
    [InlineData("9 to 5")]
    public void FindError_RejectsHoursTheScheduleCannotRead(string openingHours) =>
        OpeningHoursRules.FindError(openingHours).Should().Contain("OpenStreetMap format");

    [Fact]
    public void FindError_RejectsTooLongHours() =>
        OpeningHoursRules.FindError(string.Join("; ", Enumerable.Repeat("Mo 09:00-10:00", 30))).Should().Contain("must not exceed");

    [Fact]
    public void PlaceEditsValidate_ReportsUnreadableHoursOnTheField()
    {
        var edit = new UpdatePlaceRequest(Guid.NewGuid(), null, null, null, null, null, null, null, null, null, null, null, null,
            OpeningHours: "whenever");

        var validate = () => PlaceEdits.Validate(edit);

        validate.Should().Throw<ValidationException>()
            .Which.Errors.Should().ContainKey(OpeningHoursRules.FieldName);
    }
}
