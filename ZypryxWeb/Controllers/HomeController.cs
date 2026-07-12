using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using System.Diagnostics;
using TrenchLooter;
using Zyprix.Models;
using ZypryxWeb.Models;
using ZypryxWeb.Models.ParameterModels;
using ZypryxWeb.Models.ViewModels;
using ZypryxWeb.Services;

namespace ZypryxWeb.Controllers
{
    public class HomeController : Controller
    {
        public readonly IConfiguration _config;
        public readonly IMemoryCache _memoryCache;
        private readonly CoinDataService _coinData;

		public HomeController(IConfiguration config, IMemoryCache memoryCache, CoinDataService coinData)
		{
			_config = config;
			_memoryCache = memoryCache;
			_coinData = coinData;
		}

		public async Task<IActionResult> Index()
        {
			if (!_memoryCache.TryGetValue("homePageModelView", out HomePageModelView? model))
			{
				model = new HomePageModelView();

				string token = Utils.JwtFactory.CreateInternalServiceToken(_config, "tasker", 60);
				ZypryxClient zypryxClient = new ZypryxClient(token);

				List<Coin> coins = await zypryxClient.GetAllCoins() ?? new List<Coin>();
				List<Kline> klines = new List<Kline>();

				foreach (Coin coin in coins)
				{
					List<Kline>? coinKlines = await zypryxClient.GetKlines(coin.Id, KlineInterval.OneHour, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), DateTimeOffset.UtcNow.AddDays(-7).ToUnixTimeMilliseconds());
					if (coinKlines != null)
					{
						klines.AddRange(coinKlines);
					}
				}

				model.Coins = coins;
				model.Klines = klines;

				_memoryCache.Set("homePageModelView", model, TimeSpan.FromMinutes(30));
			}

			return View(model);
        }

		[Route("dashboard")]
		public async Task<IActionResult> Dashboard()
		{
			if (!_memoryCache.TryGetValue("homePageModelView", out HomePageModelView? model))
			{
				model = new HomePageModelView();

				string token = Utils.JwtFactory.CreateInternalServiceToken(_config, "tasker", 60);
				ZypryxClient zypryxClient = new ZypryxClient(token);

				List<Coin>? coins = await zypryxClient.GetAllCoins();
				List<Kline> klines = new List<Kline>();

				foreach (Coin coin in coins)
				{
					List<Kline>? coinKlines = await zypryxClient.GetKlines(coin.Id, KlineInterval.OneHour);
					if (coinKlines != null)
					{
						klines.AddRange(coinKlines);
					}
				}

				model.Coins = coins;
				model.Klines = klines;

				_memoryCache.Set("homePageModelView", model, TimeSpan.FromMinutes(30));
			}

			return View(model);

		}

		[HttpPost]
		public Task<CoinDataDto> GetCoinData([FromBody] KlineRequest request) =>
			_coinData.GetCoinDataAsync(request.CoinId);

		[HttpPost]
		public Task<List<Kline>?> GetKlines([FromBody] KlineRequest request) =>
			_coinData.GetKlinesAsync(request.CoinId);

		[HttpPost]
		public Task<List<Reading>?> GetReadings([FromBody] KlineRequest request) =>
			_coinData.GetReadingsAsync(request.CoinId);


		[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
