# Payment Gateway Integration

## Provider Support
Payment providers configured via environment variables/secrets. Provider abstraction separates:
- Internal checkout creation
- Provider-specific checkout
- Payment confirmation
- Webhook processing
- Refund execution
- Provider status retrieval

## Configuration
- API credentials via environment variables
- Secret keys never committed
- Webhook signing secrets
- Environment mode (test/production)
- Supported currencies
- Callback/return URLs

## Error Handling
- Authentication failures
- Invalid requests
- Provider timeouts
- Network failures
- Declined payments
- Expired checkout sessions
- Duplicate requests
- Provider outages

## Security
- Signature verification for webhooks
- Idempotency for all financial operations
- No raw card data stored
- Provider secrets protected
