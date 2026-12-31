using HubeSoft.Raumbuch.Fachlogik;

namespace HubeSoft.Raumbuch.Tests;

public sealed class BildformatTests
{
    [Theory]
    [InlineData("89504E470D0A1A0A0000", "image/png"), InlineData("FFD8FFE000", "image/jpeg")]
    [InlineData("474946383761", "image/gif"), InlineData("474946383961", "image/gif"), InlineData("524946460000000057454250", "image/webp")]
    [InlineData("", null), InlineData("8950", null), InlineData("5249464600000000", null), InlineData("524946460000000057415645", null)] // leer, abgeschnitten, WAVE
    [InlineData("3C7376673E", null), InlineData("3C68746D6C3E", null)] // <svg>, <html>
    public void Erkennen_NurNachInhalt(string hex, string? typ) => Assert.Equal(typ, Bildformat.Erkennen(Convert.FromHexString(hex)));
}
