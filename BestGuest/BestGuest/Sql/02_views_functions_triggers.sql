-- =====================================================================
-- BestGuest: представлення, функція та тригер (PostgreSQL)
-- Скрипт ідемпотентний: застосовується автоматично під час старту застосунку.
-- =====================================================================

-- ---------- Виправлення назви статусу в уже створених БД (була помилка: "В оброці") ----------
UPDATE order_statuses SET name = 'В обробці' WHERE name = 'В оброці';

-- ---------- Тригер: журнал змін статусу замовлення ----------
CREATE OR REPLACE FUNCTION fn_log_order_status() RETURNS trigger AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        INSERT INTO order_status_history (order_id, status_id, changed_at)
        VALUES (NEW.id, NEW.status_id, now());
    ELSIF NEW.status_id IS DISTINCT FROM OLD.status_id THEN
        INSERT INTO order_status_history (order_id, status_id, changed_at)
        VALUES (NEW.id, NEW.status_id, now());
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_orders_status_log ON orders;
CREATE TRIGGER trg_orders_status_log
    AFTER INSERT OR UPDATE OF status_id ON orders
    FOR EACH ROW EXECUTE FUNCTION fn_log_order_status();

-- ---------- Функція: сума замовлення за його позиціями ----------
CREATE OR REPLACE FUNCTION fn_order_total(p_order_id integer) RETURNS numeric AS $$
    SELECT COALESCE(SUM(quantity * unit_price), 0)
    FROM order_items
    WHERE order_id = p_order_id;
$$ LANGUAGE sql STABLE;

-- ---------- Представлення: деталі замовлень ----------
CREATE OR REPLACE VIEW v_order_details AS
SELECT o.id            AS order_id,
       o.created_at,
       c.name          AS customer_name,
       c.phone         AS customer_phone,
       s.name          AS status,
       p.name          AS product_name,
       f.name          AS farmer_name,
       oi.quantity,
       oi.unit_price,
       oi.quantity * oi.unit_price AS line_total
FROM orders o
JOIN customers c     ON c.id = o.customer_id
JOIN order_statuses s ON s.id = o.status_id
JOIN order_items oi  ON oi.order_id = o.id
JOIN products p      ON p.id = oi.product_id
JOIN farmers f       ON f.id = p.farmer_id;

-- ---------- Представлення: виторг за фермерами ----------
CREATE OR REPLACE VIEW v_farmer_revenue AS
SELECT f.id            AS farmer_id,
       f.name          AS farmer_name,
       COUNT(DISTINCT oi.order_id)       AS orders_count,
       COALESCE(SUM(oi.quantity * oi.unit_price), 0) AS revenue
FROM farmers f
LEFT JOIN products p     ON p.farmer_id = f.id
LEFT JOIN order_items oi ON oi.product_id = p.id
GROUP BY f.id, f.name;
