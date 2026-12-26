# Checkout and Payment Lifecycle

## Checkout Workflow
1. Student selects course
2. Frontend requests checkout creation
3. Backend authenticates student
4. Backend validates course availability
5. Backend verifies existing enrollment/purchase
6. Backend calculates authoritative price
7. Backend applies eligible discounts
8. Backend creates pending order/payment record
9. Backend creates provider checkout session
10. Frontend redirects to provider checkout
11. Provider processes payment
12. Backend verifies payment (trusted mechanism)
13. Backend updates financial transaction
14. Backend grants course access/enrollment
15. Backend generates receipt/invoice
16. Backend sends notification

## Payment Statuses
Created → Pending → Processing → Authorized → Succeeded → Failed/Cancelled/Expired
Refunded/Partially Refunded/Disputed

## Payment Return Pages
- Handle success, cancellation, failure, pending, expired, unknown, repeated refresh
- Must request authoritative status from backend
- Never grant access based on redirect URL alone
