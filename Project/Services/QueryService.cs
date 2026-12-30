using CampusMarket.Models;
using Microsoft.IdentityModel.Tokens;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CampusMarket.Services
{
	public interface IQueryService
	{
		Task<string?> RequestResponseAsync(Listing listing, List<ChatMessage> history);
	}

	public class OpenAIQueryService : IQueryService
	{
		public class ResponseMessage
		{
			[JsonPropertyName("content")]
			public string? Content { get; set; }
		}

		public class ResponseChoice
		{
			[JsonPropertyName("message")]
			public ResponseMessage? Message { get; set; }
		}

		public class Response
		{
			[JsonPropertyName("choices")]
			public List<ResponseChoice>? Choices { get; set; }
		}

		public class Message
		{
			[JsonPropertyName("content")]
			public string? Content { get; set; }
			[JsonPropertyName("role")]
			public string? Role { get; set; }
		}

		private readonly HttpClient _httpClient;
		private readonly string _apiKey;
		private readonly ILogger<OpenAIQueryService> _logger;
		private const string ModelName = "gpt-6-luna";

		public OpenAIQueryService(
			HttpClient httpClient,
			IConfiguration configuration,
			ILogger<OpenAIQueryService> logger)
		{
			_httpClient = httpClient;
			_apiKey = configuration["OpenAI:ServiceApiKey"] ?? string.Empty;
			_logger = logger;

			_httpClient.BaseAddress = new Uri("https://api.openai.com/v1/");
			_httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
			_httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("applications/json"));
			_httpClient.Timeout = TimeSpan.FromSeconds(20);
		}

		private static string GetDisplayString<TEnum>(TEnum value) where TEnum : Enum
		{
			var name = value.ToString();
			var field = typeof(TEnum).GetField(name);
			return field?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? name;
		}

		public async Task<string?> RequestResponseAsync(Listing listing, List<ChatMessage> history)
		{
			if (string.IsNullOrWhiteSpace(_apiKey))
			{
				_logger.LogWarning("OpenAI:ServiceApiKey is not configured.");
				return null;
			}

			try
			{
				string reviews = "";

				foreach (Review rev in listing.Reviews)
				{
					reviews += $"\tReview #{rev.Id}:\n";

					if (rev.Rating != null)
						reviews += $"\t- Rating: {rev.Rating}";
					if (rev.Content != null)
						reviews += $"\t- Content: {rev.Content}";
				}

				if (reviews.IsNullOrEmpty())
					reviews = "(No reviews.)";

				string systemPrompt = $"""
				You're an assistant on an e-commerce site whose role is to answer questions about a product.
				If requested information is unavailable, say so clearly.
				If the user asks something irrelevant to the product, do not answer, and redirect the conversation to be about the product.
				Always match the language of the user's question.
				Do not include any mark-up characters in your replies, only reply in plain-text.

				Product Information:
				- Title: {listing.Title}
				- Description: {listing.Description}
				- Price: {listing.Price} RON
				- Category: {listing.Category?.CategoryName}
				- Status: {GetDisplayString(listing.ProductStatus)}
				- Stock: {listing.Stock}
				- Reviews: {reviews}
				""";

				_logger.LogInformation(systemPrompt);

				var messages = new List<Message>
				{
					new() { Role = "system", Content = systemPrompt }
				};

				foreach (var item in history)
				{
					messages.Add(new Message
					{
						Role = item.IsFromUser ? "user" : "assistant",
						Content = item.Content
					});
				}

				var requestBody = new
				{
					model = ModelName,
					messages,
					reasoning_effort = "none",
					max_completion_tokens = 100
				};

				using var content = new StringContent(
					JsonSerializer.Serialize(requestBody),
					Encoding.UTF8,
					"application/json");

				using var response = await _httpClient.PostAsync("chat/completions", content);
				var responseContent = await response.Content.ReadAsStringAsync();

				if (!response.IsSuccessStatusCode)
				{
					_logger.LogError(
						"OpenAI API returned {StatusCode}: {Content}",
						response.StatusCode,
						responseContent);
					return null;
				}

				var result = JsonSerializer.Deserialize<Response>(responseContent);
				var answer = result?.Choices?.FirstOrDefault()?.Message?.Content;

				if (string.IsNullOrWhiteSpace(answer))
				{
					_logger.LogError("OpenAI returned an empty response.");
					return null;
				}

				return answer;
			}
			catch (HttpRequestException ex)
			{
				_logger.LogError(ex, "Could not reach the OpenAI API.");
				return null;
			}
			catch (TaskCanceledException ex)
			{
				_logger.LogError(ex, "The OpenAI API request timed out.");
				return null;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error while requesting an OpenAI response.");
				return null;
			}
		}

	}
}
