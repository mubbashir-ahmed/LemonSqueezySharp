using System.Net;
using System.Text.Json;
using LemonSqueezySharp.Clients;
using LemonSqueezySharp.Models.Checkouts;
using LemonSqueezySharp.Tests.TestHelpers;

namespace LemonSqueezySharp.Tests.Clients;

public class CheckoutsClientTests
{
    private const string SinglePayload = """
        {
          "data": {
            "id": "ckt_abc123",
            "type": "checkouts",
            "attributes": {
              "store_id": 1,
              "variant_id": 10,
              "custom_price": 1999,
              "product_options": {
                "name": "Pro Plan",
                "description": "Use it now",
                "redirect_url": "https://example.com/thanks",
                "receipt_button_text": "Go to dashboard",
                "enabled_variants": [10, 11]
              },
              "checkout_options": {
                "embed": true,
                "dark": true,
                "button_color": "#7047EB"
              },
              "checkout_data": {
                "email": "ada@example.com",
                "name": "Ada Lovelace",
                "discount_code": "WELCOME10",
                "custom": { "user_id": "42" }
              },
              "preview": false,
              "expires_at": null,
              "url": "https://acme.lemonsqueezy.com/checkout/buy/abc123",
              "test_mode": false,
              "created_at": "2024-06-01T00:00:00Z",
              "updated_at": "2024-06-01T00:00:00Z"
            }
          }
        }
        """;

    private const string ListPayload = """
        {
          "data": [
            { "id": "ckt_1", "type": "checkouts", "attributes": { "url": "https://example.com/c1" } },
            { "id": "ckt_2", "type": "checkouts", "attributes": { "url": "https://example.com/c2" } }
          ],
          "meta": { "page": { "number": 1, "size": 2, "total": 4 } }
        }
        """;

    private static (CheckoutsClient Client, StubHttpMessageHandler Handler) CreateSut()
    {
        var handler = new StubHttpMessageHandler();
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.lemonsqueezy.com/v1/"),
        };
        return (new CheckoutsClient(httpClient), handler);
    }

    [Fact]
    public async Task CreateAsync_posts_jsonapi_envelope_with_store_and_variant_relationships()
    {
        var (client, handler) = CreateSut();
        handler.EnqueueJson(HttpStatusCode.Created, SinglePayload);

        var result = await client.CreateAsync(new CreateCheckoutRequest
        {
            StoreId = "1",
            VariantId = "10",
            CustomPrice = 1999,
            ProductOptions = new CheckoutProductOptions
            {
                Name = "Pro Plan",
                RedirectUrl = "https://example.com/thanks",
                EnabledVariants = new List<long> { 10, 11 },
            },
            CheckoutOptions = new CheckoutOptions
            {
                Embed = true,
#pragma warning disable CS0618
                Dark = true,
#pragma warning restore CS0618
                ButtonColor = "#7047EB",
            },
            CheckoutData = new CheckoutData
            {
                Email = "ada@example.com",
                Name = "Ada Lovelace",
                DiscountCode = "WELCOME10",
            },
        });

        result.Data!.Id.Should().Be("ckt_abc123");
        result.Data.Attributes!.Url.Should().StartWith("https://acme.lemonsqueezy.com/checkout/buy/");

        var sent = JsonDocument.Parse(handler.RequestBodies[0]!).RootElement;
        var data = sent.GetProperty("data");
        data.GetProperty("type").GetString().Should().Be("checkouts");
        data.TryGetProperty("id", out _).Should().BeFalse("POST must not include an id");

        var attrs = data.GetProperty("attributes");
        attrs.GetProperty("custom_price").GetInt64().Should().Be(1999);
        attrs.GetProperty("product_options").GetProperty("name").GetString().Should().Be("Pro Plan");
        attrs.GetProperty("product_options").GetProperty("redirect_url").GetString().Should().Be("https://example.com/thanks");
        attrs.GetProperty("checkout_options").GetProperty("button_color").GetString().Should().Be("#7047EB");
        attrs.GetProperty("checkout_options").GetProperty("dark").GetBoolean().Should().BeTrue();
        attrs.GetProperty("checkout_data").GetProperty("email").GetString().Should().Be("ada@example.com");
        attrs.GetProperty("checkout_data").GetProperty("discount_code").GetString().Should().Be("WELCOME10");
        attrs.TryGetProperty("preview", out _).Should().BeFalse("nulls must not serialise");

        var rels = data.GetProperty("relationships");
        rels.GetProperty("store").GetProperty("data").GetProperty("id").GetString().Should().Be("1");
        rels.GetProperty("variant").GetProperty("data").GetProperty("id").GetString().Should().Be("10");

        handler.Requests[0].RequestUri!.AbsolutePath.Should().EndWith("/v1/checkouts");
    }

    [Theory]
    [InlineData("", "10")]
    [InlineData("1", "")]
    public async Task CreateAsync_rejects_missing_required_relationships(string storeId, string variantId)
    {
        var (client, _) = CreateSut();

        var act = () => client.CreateAsync(new CreateCheckoutRequest
        {
            StoreId = storeId,
            VariantId = variantId,
        });

        await act.Should().ThrowAsync<ArgumentException>().WithParameterName("request");
    }

    [Fact]
    public async Task GetAsync_returns_checkout_by_id_with_url()
    {
        var (client, handler) = CreateSut();
        handler.EnqueueJson(HttpStatusCode.OK, SinglePayload);

        var result = await client.GetAsync("ckt_abc123");

        result.Data!.Attributes!.Url.Should().Be("https://acme.lemonsqueezy.com/checkout/buy/abc123");
        result.Data.Attributes.CustomPrice.Should().Be(1999);
        result.Data.Attributes.CheckoutData!.Email.Should().Be("ada@example.com");
        handler.Requests[0].RequestUri!.AbsolutePath.Should().EndWith("/v1/checkouts/ckt_abc123");
    }

    [Fact]
    public async Task ListAsync_serialises_store_and_variant_filters()
    {
        var (client, handler) = CreateSut();
        handler.EnqueueJson(HttpStatusCode.OK, ListPayload);

        _ = await client.ListAsync(new CheckoutListFilter
        {
            StoreId = "1",
            VariantId = "10",
        });

        var q = handler.Requests[0].RequestUri!.Query;
        q.Should().Contain("filter%5Bstore_id%5D=1");
        q.Should().Contain("filter%5Bvariant_id%5D=10");
    }

    [Fact]
    public async Task CreateAsync_and_GetAsync_round_trip_checkout_color_overrides_and_skip_trial()
    {
        const string styledPayload = """
            {
              "data": {
                "id": "ckt_styled",
                "type": "checkouts",
                "attributes": {
                  "store_id": 1,
                  "variant_id": 10,
                  "checkout_options": {
                    "embed": true,
                    "media": false,
                    "logo": true,
                    "desc": false,
                    "discount": true,
                    "subscription_preview": true,
                    "skip_trial": true,
                    "background_color": "#111213",
                    "headings_color": "#F4F5F6",
                    "primary_text_color": "#E1E2E3",
                    "secondary_text_color": "#A1A2A3",
                    "links_color": "#7047EB",
                    "borders_color": "#2A2B2C",
                    "checkbox_color": "#7047EB",
                    "active_state_color": "#8C68F0",
                    "button_color": "#7047EB",
                    "button_text_color": "#FFFFFF",
                    "terms_privacy_color": "#88898A"
                  },
                  "url": "https://acme.lemonsqueezy.com/checkout/buy/styled"
                }
              }
            }
            """;

        var (client, handler) = CreateSut();
        handler.EnqueueJson(HttpStatusCode.Created, styledPayload);

        var created = await client.CreateAsync(new CreateCheckoutRequest
        {
            StoreId = "1",
            VariantId = "10",
            CheckoutOptions = new CheckoutOptions
            {
                Embed = true,
                Media = false,
                Logo = true,
                Desc = false,
                Discount = true,
                SubscriptionPreview = true,
                SkipTrial = true,
                BackgroundColor = "#111213",
                HeadingsColor = "#F4F5F6",
                PrimaryTextColor = "#E1E2E3",
                SecondaryTextColor = "#A1A2A3",
                LinksColor = "#7047EB",
                BordersColor = "#2A2B2C",
                CheckboxColor = "#7047EB",
                ActiveStateColor = "#8C68F0",
                ButtonColor = "#7047EB",
                ButtonTextColor = "#FFFFFF",
                TermsPrivacyColor = "#88898A",
            },
        });

        var sentOptions = JsonDocument.Parse(handler.RequestBodies[0]!)
            .RootElement
            .GetProperty("data")
            .GetProperty("attributes")
            .GetProperty("checkout_options");

        sentOptions.GetProperty("skip_trial").GetBoolean().Should().BeTrue();
        sentOptions.GetProperty("background_color").GetString().Should().Be("#111213");
        sentOptions.GetProperty("headings_color").GetString().Should().Be("#F4F5F6");
        sentOptions.GetProperty("primary_text_color").GetString().Should().Be("#E1E2E3");
        sentOptions.GetProperty("secondary_text_color").GetString().Should().Be("#A1A2A3");
        sentOptions.GetProperty("links_color").GetString().Should().Be("#7047EB");
        sentOptions.GetProperty("borders_color").GetString().Should().Be("#2A2B2C");
        sentOptions.GetProperty("checkbox_color").GetString().Should().Be("#7047EB");
        sentOptions.GetProperty("active_state_color").GetString().Should().Be("#8C68F0");
        sentOptions.GetProperty("button_color").GetString().Should().Be("#7047EB");
        sentOptions.GetProperty("button_text_color").GetString().Should().Be("#FFFFFF");
        sentOptions.GetProperty("terms_privacy_color").GetString().Should().Be("#88898A");
        sentOptions.TryGetProperty("dark", out _).Should().BeFalse("unset obsolete dark option must not serialise");

        var opts = created.Data!.Attributes!.CheckoutOptions!;
        opts.SkipTrial.Should().BeTrue();
        opts.BackgroundColor.Should().Be("#111213");
        opts.HeadingsColor.Should().Be("#F4F5F6");
        opts.PrimaryTextColor.Should().Be("#E1E2E3");
        opts.SecondaryTextColor.Should().Be("#A1A2A3");
        opts.LinksColor.Should().Be("#7047EB");
        opts.BordersColor.Should().Be("#2A2B2C");
        opts.CheckboxColor.Should().Be("#7047EB");
        opts.ActiveStateColor.Should().Be("#8C68F0");
        opts.ButtonColor.Should().Be("#7047EB");
        opts.ButtonTextColor.Should().Be("#FFFFFF");
        opts.TermsPrivacyColor.Should().Be("#88898A");
    }
}
