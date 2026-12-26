# Webhook Security and Idempotency

## Signature Verification
- Verify using provider's documented method
- Use correct signing secret
- Validate before processing
- Reject invalid signatures
- No secret disclosure in logs

## Idempotency
- Use durable event identifiers
- Handle duplicate, delayed, out-of-order delivery
- No duplicate enrollments, earnings, invoices, refunds
- No repeated financial fulfillment

## Processing Pipeline
1. Receive event
2. Verify authenticity
3. Identify provider event
4. Check already processed
5. Validate internal transaction
6. Validate state transition
7. Persist financial update safely
8. Trigger domain event
9. Fulfill course/subscription access
10. Record processing result

## Failure Handling
- Preserve transaction history
- Don't discard failed attempts
- Safe retry when appropriate
- Idempotency keys
- Avoid duplicate charges
- No paid access before confirmation
