using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ReflecBeatSimulator.Core;
using UnityEngine;

namespace ReflecBeatSimulator.Tests.EditMode
{
    /// <summary>Keeps the examples in docs/authoring.md correct.</summary>
    public class AuthoringGuideTests
    {
        private static string ReadGuide()
        {
            string path = Path.Combine(Application.dataPath, "..", "docs", "authoring.md");
            return File.ReadAllText(path).Replace("\r\n", "\n");
        }

        [Test]
        public void EveryCompleteChartInTheGuideParses()
        {
            Chart[] charts = Regex.Matches(ReadGuide(), "```json\n(.*?)```", RegexOptions.Singleline)
                .Cast<Match>()
                .Select(match => match.Groups[1].Value)
                .Where(json => json.Contains("\"version\""))
                .Select(ChartParser.Parse)
                .ToArray();

            Assert.That(charts.Select(c => c.Meta.Title), Is.EquivalentTo(new[] { "First Chart", "My Song" }));
            Assert.That(charts.Select(c => c.Notes.Count), Has.All.GreaterThan(0));
        }

        [Test]
        public void SignalDriftNumbersInTheGuideMatchTheChart()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "charts", "signal-drift", "signal-drift.rbchart.json");
            Chart chart = ChartParser.Parse(File.ReadAllText(path));
            Note[] rival = chart.Notes.Where(n => n.IsRival).ToArray();
            Note[] player = chart.Notes.Where(n => !n.IsRival).ToArray();
            BpmChange change = chart.Timing.BpmChanges[1];
            double changeSec = new TimingConverter(chart.Timing).TickToSeconds(change.Tick);

            int rivalDamage = rival.Length * Constants.CpuHitDamage + rival.Count(n => n.IsGold) * Constants.CpuGoldDamageBonus;
            int greatGauge = player.Length * Constants.GreatGaugeGain + player.Count(n => n.IsGold) * Constants.GoldGaugeBonus;

            string guide = ReadGuide();
            Assert.That(guide, Does.Contain($"`{rival.Length} * 8 + {rival.Count(n => n.IsGold)} * 4 = {rivalDamage}` HP"));
            Assert.That(guide, Does.Contain($"`{player.Length} * 10 + {player.Count(n => n.IsGold)} * 10 = {greatGauge}` points"));
            Assert.That(guide, Does.Contain($"`{chart.Rival.PlayerHp}` leaves {chart.Rival.PlayerHp - rivalDamage} HP"));
            Assert.That(guide, Does.Contain($"With `{chart.Rival.RivalHp}`, the rival"));
            Assert.That(guide, Does.Contain($"{{ \"tick\": {change.Tick}, \"bpm\": 144.0 }}"));
            Assert.That(changeSec, Is.EqualTo(41.25).Within(1e-9));
        }
    }
}
