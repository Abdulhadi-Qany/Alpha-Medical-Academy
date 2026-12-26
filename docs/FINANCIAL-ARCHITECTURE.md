# Financial Architecture

## Overview
Alpha Medical Academy's financial ecosystem handles course purchasing, subscriptions, refunds, instructor earnings, payouts, and reconciliation through real payment provider integrations.

## Backend Controllers
- PaymentsController — checkout, transactions, payment history
- PaymentWebhooksController — webhook processing
- AdminPaymentsController — admin financial management

## Frontend Pages
- CheckoutPage — course checkout
- PaymentReturnPage — payment return handling
- MyPaymentsPage — student payment history
- AdminPaymentsPage — admin financial management

## Financial Entities
- Payment, PaymentTransaction, PaymentAttempt
- Order, OrderItem, CoursePurchase
- Subscription, SubscriptionPlan, SubscriptionInvoice
- Refund, Invoice, Receipt
- InstructorEarning, Commission, Payout, PayoutTransaction

## Financial Invariants
- Every transaction has unique internal ID
- Provider references stored safely
- Monetary calculations use decimal precision
- Currency explicitly represented
- Refund totals cannot exceed refundable amounts
- Duplicate payments don't create duplicate entitlements
- Duplicate webhooks don't create duplicate effects
- Financial history traceable
- Completed records not silently overwritten
