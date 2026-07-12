using Microsoft.Extensions.Caching.Memory;
using TrenchLooter;
using Zyprix.Models;
using ZypryxWeb.Models.ViewModels;

namespace ZypryxWeb.Services
{
	/// <summary>
	/// Fetches klines and readings for a coin from the Zypryx API (memory-cached)
	/// and assembles the dashboard payload: candles merged with per-model signals,
	/// plus the newest reading per model for the right panel.
	/// </summary>
	public class CoinDataService
	{
		private readonly IConfiguration _config;
		private readonly IMemoryCache _cache;

		private static readonly TimeSpan KlineCacheTtl = TimeSpan.FromMinutes(10);
		private static readonly TimeSpan ReadingCacheTtl = TimeSpan.FromMinutes(10);

		public CoinDataService(IConfiguration config, IMemoryCache cache)
		{
			_config = config;
			_cache = cache;
		}

		public async Task<CoinDataDto> GetCoinDataAsync(int coinId)
		{
			List<Kline>? klines = await GetKlinesAsync(coinId);
			if (klines == null || !klines.Any()) return new CoinDataDto();

			List<Reading> readings = await GetReadingsAsync(coinId) ?? new List<Reading>();

			Dictionary<DateTime, Reading> model1Lookup = BuildLookup(readings, 1);
			Dictionary<DateTime, Reading> model2Lookup = BuildLookup(readings, 2);

			List<KlineDto> merged = klines.Select(k =>
			{
				DateTime kTime = NormalizeHour(
					DateTimeOffset.FromUnixTimeMilliseconds(k.KlineOpenTime.Value).UtcDateTime);

				model1Lookup.TryGetValue(kTime, out var r1);
				model2Lookup.TryGetValue(kTime, out var r2);

				return ToKlineDto(k, r1, r2);
			}).ToList();

			return new CoinDataDto
			{
				Klines = merged,
				Latest1 = LatestSignal(readings, 1),
				Latest2 = LatestSignal(readings, 2)
			};
		}

		public async Task<List<Kline>?> GetKlinesAsync(int coinId)
		{
			if (!_cache.TryGetValue($"klines_{coinId}", out List<Kline>? klines))
			{
				klines = await CreateClient().GetKlines(coinId, KlineInterval.OneHour, null, null);
				if (klines == null || !klines.Any())
				{
					return null;
				}

				klines = klines.OrderBy(k => k.KlineOpenTime).ToList();

				_cache.Set($"klines_{coinId}", klines, KlineCacheTtl);
			}

			return klines;
		}

		public async Task<List<Reading>?> GetReadingsAsync(int coinId)
		{
			if (!_cache.TryGetValue($"readings_{coinId}", out List<Reading>? readings))
			{
				readings = await CreateClient().GetReadings(coinId);
				if (readings == null || !readings.Any())
				{
					return null;
				}

				readings = readings.OrderBy(r => r.TimeStampUTC).ToList();

				_cache.Set($"readings_{coinId}", readings, ReadingCacheTtl);
			}

			return readings;
		}

		private ZypryxClient CreateClient() =>
			new ZypryxClient(Utils.JwtFactory.CreateInternalServiceToken(_config, "tasker", 60));

		// Per-model lookup keyed by normalized hour; last reading wins on duplicates.
		private static Dictionary<DateTime, Reading> BuildLookup(List<Reading> readings, int modelId) =>
			readings.Where(r => r.ModelId == modelId)
				.GroupBy(r => NormalizeHour(r.TimeStampUTC))
				.ToDictionary(g => g.Key, g => g.Last());

		// Newest reading per model straight from the readings list (ordered by
		// TimeStampUTC), so the right panel never loses it to a kline cache that
		// hasn't picked up the latest hour yet.
		private static LatestSignalDto? LatestSignal(List<Reading> readings, int modelId)
		{
			Reading? r = readings.LastOrDefault(x => x.ModelId == modelId);
			if (r == null) return null;

			return new LatestSignalDto
			{
				Signal = r.FinalSignal,
				ProbSell = r.ProbSell,
				ProbHold = r.ProbHold,
				ProbBuy = r.ProbBuy,
				Time = new DateTimeOffset(r.TimeStampUTC.AsUtc()).ToUnixTimeMilliseconds()
			};
		}

		private static KlineDto ToKlineDto(Kline k, Reading? r1, Reading? r2) => new()
		{
			Open = k.OpenPrice ?? 0m,
			High = k.HighPrice ?? 0m,
			Low = k.LowPrice ?? 0m,
			Close = k.ClosePrice ?? 0m,
			Volume = k.Volume ?? 0m,
			Time = k.KlineOpenTime.Value,
			Signal = r1?.FinalSignal,
			ProbSell = r1?.ProbSell ?? 0.0,
			ProbHold = r1?.ProbHold ?? 0.0,
			ProbBuy = r1?.ProbBuy ?? 0.0,
			Signal2 = r2?.FinalSignal,
			ProbSell2 = r2?.ProbSell ?? 0.0,
			ProbHold2 = r2?.ProbHold ?? 0.0,
			ProbBuy2 = r2?.ProbBuy ?? 0.0
		};

		private static DateTime NormalizeHour(DateTime dt)
		{
			DateTime utc = dt.AsUtc();
			return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, DateTimeKind.Utc);
		}
	}
}
