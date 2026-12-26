# Subscription Management

## Subscription Plans
- Plan name, description, price, currency
- Billing interval, duration, features, eligibility
- Active/inactive status, trial period, renewal policy

## Subscription Lifecycle
Subscribe → Activate → Renew → Upgrade/Downgrade → Cancel → Expire
Backend authoritative for subscription status

## Subscription States
Pending, Trialing, Active, Past Due, Paused, Cancelled, Expired, Incomplete

## Recurring Payments
- Provider-supported recurring billing
- Renewal webhooks, failed renewal handling
- Payment retries, grace periods
- Cancellation timing, subscription expiry
- Access revocation

## Subscription Cancellation
- Clear cancellation policy
- Authenticated requests
- Correct cancellation timing
- Provider subscription updated
- Internal records consistent
- Student confirmation
- Auditable action
