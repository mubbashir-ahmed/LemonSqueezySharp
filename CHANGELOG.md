# Changelog

All notable changes to `LemonSqueezySharp` will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

> **Pre-1.0 notice:** While `LemonSqueezySharp` is on `0.x` versions, minor releases may introduce breaking public API adjustments. Any breaking changes and migration notes are called out explicitly below.

## [Unreleased]

### Added

- `Sort` query support on `ListFilter` (`#8`).
- Contributor guidelines (`CONTRIBUTING.md`), issue/PR templates, and expanded `README.md` documentation.

## [0.1.0-beta.2] - 2026-10-23

### Changed

- Removed unused package reference and refined default `tests/**` item exclusions in `LemonSqueezySharp.csproj` for cleaner NuGet packaging.

## [0.1.0-beta.1] - 2026-10-23

### Added

- Initial `0.1.0` preview baseline of the unofficial .NET SDK for the Lemon Squeezy API:
  - Strongly-typed resource clients exposed through `ILemonSqueezyClient` covering Users, Stores, Customers, Products, Variants, Prices, Files, Orders, Order Items, Subscriptions, Subscription Invoices, Subscription Items, Usage Records, Discounts, Discount Redemptions, License Keys, License Key Instances, Checkouts, Webhooks, Affiliates, and the License API (`ActivateAsync`, `DeactivateAsync`, `ValidateAsync`).
  - `IHttpClientFactory` and `IOptions<LemonSqueezyOptions>` dependency injection registration (`AddLemonSqueezy`) with startup options validation.
  - Optional standard Polly resilience pipeline registration via `AddLemonSqueezyResilience()`.
  - JSON:API envelopes (`JsonApiResponse<T>`, `JsonApiCollectionResponse<T>`, relationship and pagination models).
  - Typed exception hierarchy (`LemonSqueezyAuthenticationException`, `LemonSqueezyNotFoundException`, `LemonSqueezyValidationException`, `LemonSqueezyRateLimitException`, `LemonSqueezyApiException`) preserving `x-request-id` and `Retry-After`.
  - Constant-time HMAC-SHA256 webhook signature verification (`IWebhookVerifier`) and strongly-typed webhook event parsing (`IWebhookEventParser`).
  - Multi-targeting for `net10.0` and `netstandard2.0` (verified across `net10.0`, `net48`, and `net472`).

[Unreleased]: https://github.com/mubbashir-ahmed/LemonSqueezySharp/compare/v0.1.0-beta.2...HEAD
[0.1.0-beta.2]: https://github.com/mubbashir-ahmed/LemonSqueezySharp/compare/v0.1.0-beta.1...v0.1.0-beta.2
[0.1.0-beta.1]: https://github.com/mubbashir-ahmed/LemonSqueezySharp/releases/tag/v0.1.0-beta.1
