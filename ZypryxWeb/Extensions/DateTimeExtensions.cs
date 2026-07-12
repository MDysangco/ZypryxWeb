namespace ZypryxWeb
{
	public static class DateTimeExtensions
	{
		/// <summary>
		/// Undo the JSON deserializer's local-time conversion. API timestamps
		/// arrive with a "+00:00" offset, which System.Text.Json converts to server-local times
		/// </summary>
		public static DateTime AsUtc(this DateTime dt) =>
			dt.Kind == DateTimeKind.Local
				? dt.ToUniversalTime()
				: DateTime.SpecifyKind(dt, DateTimeKind.Utc);
	}
}
