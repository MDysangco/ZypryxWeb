using Zyprix.Models;

namespace ZypryxWeb.Models.ViewModels
{
	public class HomePageModelView
	{
		public List<Coin>? Coins { get; set; }
		public List<Kline>? Klines { get; set; }
	}

	public class KlineDto
	{
		public decimal Open { get; set; }
		public decimal High { get; set; }
		public decimal Low { get; set; }
		public decimal Close { get; set; }
		public decimal Volume { get; set; }
		public long Time { get; set; }
		public string ? Signal { get; set; }
		public double ProbSell { get; set; }
		public double ProbHold { get; set; }
		public double ProbBuy { get; set; }
		public string ? Signal2 { get; set; }
		public double ProbSell2 { get; set; }
		public double ProbHold2 { get; set; }
		public double ProbBuy2 { get; set; }
	}

	public class CoinDataDto
	{
		public List<KlineDto> Klines { get; set; } = new();
		public LatestSignalDto? Latest1 { get; set; }
		public LatestSignalDto? Latest2 { get; set; }
	}

	public class LatestSignalDto
	{
		public string? Signal { get; set; }
		public double ProbSell { get; set; }
		public double ProbHold { get; set; }
		public double ProbBuy { get; set; }
		public long Time { get; set; }
	}

}
