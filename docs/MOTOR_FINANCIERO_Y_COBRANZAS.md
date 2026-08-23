# 📈 Motor Financiero, Amortizaciones y Cobranzas

> **PrestaPro Financial Engine Core Specification**  
> Documento que detalla las fórmulas matemáticas, sistemas de amortización, cascada de imputación contable, cálculo de punitorios de mora y arqueo de caja.

---

## 1. Sistemas de Amortización Soportados

PrestaPro implementa 4 sistemas de amortización estándar con soporte multi-frecuencia (**Diario, Semanal, Quincenal y Mensual**):

### 🇫🇷 A. Sistema Francés (Cuota Fija / Interés Decreciente)
- **Fórmula de la Cuota:**
  $$C = P \cdot \frac{i \cdot (1 + i)^n}{(1 + i)^n - 1}$$
  *Donde $P$ = Capital Otorgado, $i$ = Tasa periódica, $n$ = Cantidad de cuotas.*
- **Comportamiento:** La cuota total se mantiene constante. El componente de interés disminuye con el tiempo y la amortización de capital aumenta progresivamente.

### 🇩🇪 B. Sistema Alemán (Amortización de Capital Constante)
- **Amortización Periódica de Capital:**
  $$A = \frac{P}{n}$$
- **Interés Periódico:**
  $$I_k = \text{Saldo Deudor}_{k-1} \cdot i$$
- **Cuota Total:** $C_k = A + I_k$ (la cuota decrece período tras período).

### 🇺🇸 C. Sistema Americano (Interés Periódico + Capital al Vencimiento)
- **Cuotas 1 a $n-1$:** $C = P \cdot i$ (solo intereses).
- **Cuota Final $n$:** $C_n = P + (P \cdot i)$ (devolución íntegra del capital + interés final).

### ⚡ D. Tasa Fija Directa (Flat Rate / Crédito Rápido / Diario)
- **Interés Total:** $I_{\text{total}} = P \cdot i \cdot n$
- **Cuota Fija:** $C = \frac{P + I_{\text{total}}}{n}$
- Ideal para préstamos comerciales diarios o semanales de comercio minorista.

---

## 2. Cascada de Imputación Contable en Pagos

Al ingresar un pago (individual o en cascada), PrestaPro sigue rigurosamente el principio contable financiero:

```
[Monto Abonado por el Cliente]
        │
        ▼
1. Punitorios por Mora Devengados ──> (Se cancela primero el recargo por mora)
        │
        ▼
2. Interés Compensatorio Pendiente ──> (Se cancela el interés de la cuota)
        │
        ▼
3. Amortización de Capital Puro  ──> (Reduce el saldo deudor del préstamo)
```

---

## 3. Fórmulas de Punitorios de Mora

- **Días de Atraso Efectivos:**
  $$\text{Días Mora} = \max(0, (\text{Fecha Cobro} - \text{Fecha Vencimiento}) - \text{Días de Gracia})$$
- **Recargo Moratorio:**
  $$\text{Monto Mora} = \text{Monto Cuota} \cdot \left(\frac{\text{Tasa Mora Diaria}}{100}\right) \cdot \text{Días Mora}$$

---

## 4. Cancelación Anticipada (Early Payoff / Liquidación)

Cuando un prestatario decide cancelar su préstamo antes de término:
1. Se calcula el **Capital Pendiente no amortizado** de las cuotas futuras.
2. Se **descuentan al 100% los intereses futuros no devengados**.
3. Se adiciona únicamente la mora devengada a la fecha de pago.
4. El cliente obtiene un ahorro transparente y el préstamo queda marcado como `Finalizado`.

---

## 5. Tesorería, Arqueo y Control de Bóveda

```
                  ┌─────────────────────────────────┐
                  │    BÓVEDA / CAJA FUERTE CENTRAL │
                  └────────────────┬────────────────┘
                                   │
              Transferencia /      │ Rendición Diaria de
              Fondo Inicial        │ Cobranzas
                                   ▼
                  ┌─────────────────────────────────┐
                  │   CAJAS AUXILIARES / COBRADORES │
                  └─────────────────────────────────┘
                                   │
                                   ▼
                      Cobro a Clientes en Calle /
                      Comprobante Térmico ESC/POS
```

- **Arqueo de Caja Diario:**
  $$\text{Diferencia} = \text{Saldo Físico Contado} - \text{Saldo Teórico del Sistema}$$
  - $\text{Diferencia} = 0$: Caja cuadrada perfectamente.
  - $\text{Diferencia} < 0$: Faltante de caja (requiere justificación en observaciones).
  - $\text{Diferencia} > 0$: Sobrante de caja.
