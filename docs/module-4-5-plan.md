# Work orders and inventory

Implement the supplied Module 4/5 specification using the existing MVC, Turkish UI and EF conventions. No commits.

1. Add service tests covering shortage atomicity, production, MRP, negative stock, sales order conversion and shipping; use isolated InMemory databases with transaction warnings ignored.
2. Add WorkOrder/StockMovement entities and mappings, shared operation results, scoped inventory, requirements, work order, production and shipping services. Inventory owns stock updates; production stages all movements and saves once in a transaction. Use concurrency tokens to reject lost stock updates.
3. Add manual creation, requirements, completion/cancellation, inventory filters/adjustments, linked order actions and material ledger views. Preserve existing controller constructor compatibility for existing tests.
4. Seed opening balances, backdated production and shipments through services; retain shortage and sufficient planned examples and idempotency.
5. Generate AddWorkOrdersAndStockMovements migration; build and run full test suite. Review schema, ledger consistency and invalid operations.

The supplied API returns an empty requirements list for missing BOM; consumers show the specified Turkish message and never treat an empty list as sufficient.
