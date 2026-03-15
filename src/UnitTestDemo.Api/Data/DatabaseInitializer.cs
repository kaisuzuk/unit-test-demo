using Npgsql;

namespace UnitTestDemo.Api.Data;

public sealed class DatabaseInitializer
{
    private readonly NpgsqlDataSource _dataSource;

    public DatabaseInitializer(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task InitializeAsync()
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS accounts (
                id uuid PRIMARY KEY,
                account_code text NOT NULL UNIQUE,
                account_name text NOT NULL,
                created_at_utc timestamptz NOT NULL
            );

            CREATE TABLE IF NOT EXISTS users (
                id uuid PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id),
                email text NOT NULL,
                display_name text NOT NULL,
                is_active boolean NOT NULL,
                updated_at_utc timestamptz NOT NULL,
                CONSTRAINT uq_users_account_email UNIQUE (account_id, email)
            );

            CREATE TABLE IF NOT EXISTS otp_requests (
                id uuid PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id),
                user_id uuid NOT NULL REFERENCES users(id),
                code text NOT NULL,
                requested_at_utc timestamptz NOT NULL,
                expires_at_utc timestamptz NOT NULL,
                consumed_at_utc timestamptz NULL
            );

            CREATE TABLE IF NOT EXISTS suppliers (
                id uuid PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id),
                supplier_code text NOT NULL,
                supplier_name text NOT NULL,
                contact_name text NOT NULL,
                phone_number text NOT NULL,
                updated_at_utc timestamptz NOT NULL,
                CONSTRAINT uq_suppliers_account_code UNIQUE (account_id, supplier_code)
            );

            CREATE TABLE IF NOT EXISTS warehouses (
                id uuid PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id),
                warehouse_code text NOT NULL,
                warehouse_name text NOT NULL,
                address text NOT NULL,
                is_active boolean NOT NULL,
                updated_at_utc timestamptz NOT NULL,
                CONSTRAINT uq_warehouses_account_code UNIQUE (account_id, warehouse_code)
            );

            CREATE TABLE IF NOT EXISTS products (
                id uuid PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id),
                product_code text NOT NULL,
                product_name text NOT NULL,
                supplier_id uuid NOT NULL REFERENCES suppliers(id),
                unit_price numeric(18,2) NOT NULL,
                is_active boolean NOT NULL,
                updated_at_utc timestamptz NOT NULL,
                CONSTRAINT uq_products_account_code UNIQUE (account_id, product_code)
            );

            CREATE TABLE IF NOT EXISTS order_reasons (
                id uuid PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id),
                reason_code text NOT NULL,
                reason_name text NOT NULL,
                sort_order integer NOT NULL,
                updated_at_utc timestamptz NOT NULL,
                CONSTRAINT uq_order_reasons_account_code UNIQUE (account_id, reason_code)
            );

            CREATE TABLE IF NOT EXISTS inventory_adjustment_reasons (
                id uuid PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id),
                reason_code text NOT NULL,
                reason_name text NOT NULL,
                adjustment_type text NOT NULL,
                sort_order integer NOT NULL,
                updated_at_utc timestamptz NOT NULL,
                CONSTRAINT uq_inventory_adjustment_reasons_account_code UNIQUE (account_id, reason_code)
            );

            CREATE TABLE IF NOT EXISTS orders (
                id uuid PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id),
                ordered_by_user_id uuid NOT NULL REFERENCES users(id),
                supplier_id uuid NOT NULL REFERENCES suppliers(id),
                warehouse_id uuid NOT NULL REFERENCES warehouses(id),
                order_reason_id uuid NOT NULL REFERENCES order_reasons(id),
                order_number text NOT NULL,
                status text NOT NULL,
                notes text NOT NULL,
                total_amount numeric(18,2) NOT NULL,
                ordered_at_utc timestamptz NOT NULL,
                created_at_utc timestamptz NOT NULL
            );

            CREATE TABLE IF NOT EXISTS order_details (
                id uuid PRIMARY KEY,
                order_id uuid NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
                product_id uuid NOT NULL REFERENCES products(id),
                quantity integer NOT NULL,
                unit_price numeric(18,2) NOT NULL,
                line_total numeric(18,2) NOT NULL
            );

            CREATE TABLE IF NOT EXISTS inventory_adjustments (
                id uuid PRIMARY KEY,
                account_id uuid NOT NULL REFERENCES accounts(id),
                adjusted_by_user_id uuid NOT NULL REFERENCES users(id),
                product_id uuid NOT NULL REFERENCES products(id),
                warehouse_id uuid NOT NULL REFERENCES warehouses(id),
                inventory_adjustment_reason_id uuid NOT NULL REFERENCES inventory_adjustment_reasons(id),
                quantity_delta integer NOT NULL,
                unit_cost numeric(18,2) NOT NULL,
                reference_number text NOT NULL,
                notes text NOT NULL,
                adjusted_at_utc timestamptz NOT NULL
            );
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using (var command = new NpgsqlCommand(sql, connection))
        {
            await command.ExecuteNonQueryAsync();
        }

        await SeedAsync(connection);
    }

    private static async Task SeedAsync(NpgsqlConnection connection)
    {
        var now = DateTime.UtcNow;
        var accountId = Guid.Parse("a1000000-0000-0000-0000-000000000001");
        var buyerId = Guid.Parse("b1000000-0000-0000-0000-000000000001");
        var managerId = Guid.Parse("b1000000-0000-0000-0000-000000000002");
        var supplierAId = Guid.Parse("c1000000-0000-0000-0000-000000000001");
        var supplierBId = Guid.Parse("c1000000-0000-0000-0000-000000000002");
        var warehouseMainId = Guid.Parse("d1000000-0000-0000-0000-000000000001");
        var warehouseOverflowId = Guid.Parse("d1000000-0000-0000-0000-000000000002");
        var productNotebookId = Guid.Parse("e1000000-0000-0000-0000-000000000001");
        var productPenId = Guid.Parse("e1000000-0000-0000-0000-000000000002");
        var productTapeId = Guid.Parse("e1000000-0000-0000-0000-000000000003");
        var orderReasonRestockId = Guid.Parse("f1000000-0000-0000-0000-000000000001");
        var orderReasonCampaignId = Guid.Parse("f1000000-0000-0000-0000-000000000002");
        var adjustmentReasonOpeningId = Guid.Parse("11000000-0000-0000-0000-000000000001");
        var adjustmentReasonDamageId = Guid.Parse("11000000-0000-0000-0000-000000000002");

        const string seedSql = """
            INSERT INTO accounts (id, account_code, account_name, created_at_utc)
            VALUES (@account_id, @account_code, @account_name, @now)
            ON CONFLICT (id) DO NOTHING;

            INSERT INTO users (id, account_id, email, display_name, is_active, updated_at_utc)
            VALUES
                (@buyer_id, @account_id, 'buyer@demo.local', 'Demo Buyer', TRUE, @now),
                (@manager_id, @account_id, 'manager@demo.local', 'Demo Manager', TRUE, @now)
            ON CONFLICT (id) DO NOTHING;

            INSERT INTO suppliers (id, account_id, supplier_code, supplier_name, contact_name, phone_number, updated_at_utc)
            VALUES
                (@supplier_a_id, @account_id, 'SUP-100', 'Northwind Supply', 'Alicia Wright', '+1-555-0100', @now),
                (@supplier_b_id, @account_id, 'SUP-200', 'Stationery Partners', 'Darren Mills', '+1-555-0200', @now)
            ON CONFLICT (id) DO NOTHING;

            INSERT INTO warehouses (id, account_id, warehouse_code, warehouse_name, address, is_active, updated_at_utc)
            VALUES
                (@warehouse_main_id, @account_id, 'WHS-MAIN', 'Main Warehouse', '100 Inventory Ave', TRUE, @now),
                (@warehouse_overflow_id, @account_id, 'WHS-OVF', 'Overflow Warehouse', '200 Storage Rd', TRUE, @now)
            ON CONFLICT (id) DO NOTHING;

            INSERT INTO products (id, account_id, product_code, product_name, supplier_id, unit_price, is_active, updated_at_utc)
            VALUES
                (@product_notebook_id, @account_id, 'PRD-100', 'A5 Notebook', @supplier_a_id, 4.50, TRUE, @now),
                (@product_pen_id, @account_id, 'PRD-200', 'Ballpoint Pen', @supplier_a_id, 1.20, TRUE, @now),
                (@product_tape_id, @account_id, 'PRD-300', 'Packing Tape', @supplier_b_id, 2.75, TRUE, @now)
            ON CONFLICT (id) DO NOTHING;

            INSERT INTO order_reasons (id, account_id, reason_code, reason_name, sort_order, updated_at_utc)
            VALUES
                (@order_reason_restock_id, @account_id, 'RESTOCK', 'Regular Restock', 1, @now),
                (@order_reason_campaign_id, @account_id, 'CAMPAIGN', 'Campaign Preparation', 2, @now)
            ON CONFLICT (id) DO NOTHING;

            INSERT INTO inventory_adjustment_reasons (id, account_id, reason_code, reason_name, adjustment_type, sort_order, updated_at_utc)
            VALUES
                (@adjustment_reason_opening_id, @account_id, 'OPENING', 'Opening Balance', 'INCREASE', 1, @now),
                (@adjustment_reason_damage_id, @account_id, 'DAMAGE', 'Damaged Stock', 'DECREASE', 2, @now)
            ON CONFLICT (id) DO NOTHING;

            INSERT INTO inventory_adjustments (
                id, account_id, adjusted_by_user_id, product_id, warehouse_id,
                inventory_adjustment_reason_id, quantity_delta, unit_cost, reference_number, notes, adjusted_at_utc)
            VALUES
                ('12000000-0000-0000-0000-000000000001', @account_id, @manager_id, @product_notebook_id, @warehouse_main_id, @adjustment_reason_opening_id, 100, 4.50, 'ADJ-OPEN-001', 'Initial stock load', @now),
                ('12000000-0000-0000-0000-000000000002', @account_id, @manager_id, @product_pen_id, @warehouse_main_id, @adjustment_reason_opening_id, 250, 1.20, 'ADJ-OPEN-002', 'Initial stock load', @now)
            ON CONFLICT (id) DO NOTHING;
            """;

        await using var command = new NpgsqlCommand(seedSql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("account_code", "demo-retail");
        command.Parameters.AddWithValue("account_name", "Demo Retail Account");
        command.Parameters.AddWithValue("buyer_id", buyerId);
        command.Parameters.AddWithValue("manager_id", managerId);
        command.Parameters.AddWithValue("supplier_a_id", supplierAId);
        command.Parameters.AddWithValue("supplier_b_id", supplierBId);
        command.Parameters.AddWithValue("warehouse_main_id", warehouseMainId);
        command.Parameters.AddWithValue("warehouse_overflow_id", warehouseOverflowId);
        command.Parameters.AddWithValue("product_notebook_id", productNotebookId);
        command.Parameters.AddWithValue("product_pen_id", productPenId);
        command.Parameters.AddWithValue("product_tape_id", productTapeId);
        command.Parameters.AddWithValue("order_reason_restock_id", orderReasonRestockId);
        command.Parameters.AddWithValue("order_reason_campaign_id", orderReasonCampaignId);
        command.Parameters.AddWithValue("adjustment_reason_opening_id", adjustmentReasonOpeningId);
        command.Parameters.AddWithValue("adjustment_reason_damage_id", adjustmentReasonDamageId);
        command.Parameters.AddWithValue("now", now);
        await command.ExecuteNonQueryAsync();
    }
}
