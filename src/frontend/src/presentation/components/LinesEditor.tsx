import {
  CButton,
  CFormInput,
  CFormSelect,
  CTable,
  CTableBody,
  CTableDataCell,
  CTableFoot,
  CTableHead,
  CTableHeaderCell,
  CTableRow,
} from '@coreui/react'
import type { Product } from '../../domain/catalog/Product'
import { documentTotal, lineTotal, newDraftLine, type DraftLine } from '../../domain/documents/Document'
import { formatMoney } from '../formatting'

interface Props {
  lines: DraftLine[]
  products: Product[]
  errors: Readonly<Record<string, string[]>>
  onChange: (lines: DraftLine[]) => void
  /**
   * Purchases: the user types the unit cost. Sales: the unit price comes from the catalog and is frozen
   * by the backend (RN-06), so it is shown read-only.
   */
  unitValue: { label: string; editable: true } | { label: string; editable: false; of: (product: Product | undefined) => number }
}

/** Editable lines of a purchase or a sale, with line totals and the document total. */
export function LinesEditor({ lines, products, errors, onChange, unitValue }: Props) {
  const productById = new Map(products.map((product) => [product.id, product]))
  const valueOf = (line: DraftLine) =>
    unitValue.editable ? Number(line.unitCost) : unitValue.of(line.productId === null ? undefined : productById.get(line.productId))
  const update = (key: number, change: Partial<DraftLine>) =>
    onChange(lines.map((line) => (line.key === key ? { ...line, ...change } : line)))

  return (
    <CTable responsive align="middle" small>
      <CTableHead>
        <CTableRow>
          <CTableHeaderCell style={{ minWidth: 260 }}>Product</CTableHeaderCell>
          <CTableHeaderCell style={{ width: 130 }}>Quantity</CTableHeaderCell>
          <CTableHeaderCell style={{ width: 170 }}>{unitValue.label}</CTableHeaderCell>
          <CTableHeaderCell className="text-end" style={{ width: 160 }}>
            Line total
          </CTableHeaderCell>
          <CTableHeaderCell style={{ width: 60 }} />
        </CTableRow>
      </CTableHead>
      <CTableBody>
        {lines.map((line, index) => {
          const fieldError = (field: string) => errors[`Lines[${index}].${field}`]?.join(' ')
          return (
            <CTableRow key={line.key}>
              <CTableDataCell>
                <CFormSelect
                  aria-label={`Product of line ${index + 1}`}
                  value={line.productId ?? ''}
                  onChange={(event) => update(line.key, { productId: event.target.value ? Number(event.target.value) : null })}
                  invalid={Boolean(fieldError('ProductId'))}
                  feedbackInvalid={fieldError('ProductId')}
                  options={[
                    { label: 'Select a product…', value: '' },
                    ...products.map((product) => ({
                      label: `${product.sku} · ${product.name} (stock ${product.currentStock})`,
                      value: String(product.id),
                    })),
                  ]}
                />
              </CTableDataCell>
              <CTableDataCell>
                <CFormInput
                  aria-label={`Quantity of line ${index + 1}`}
                  type="number"
                  min={1}
                  step={1}
                  value={line.quantity}
                  onChange={(event) => update(line.key, { quantity: event.target.value })}
                  invalid={Boolean(fieldError('Quantity'))}
                  feedbackInvalid={fieldError('Quantity')}
                />
              </CTableDataCell>
              <CTableDataCell>
                {unitValue.editable ? (
                  <CFormInput
                    aria-label={`${unitValue.label} of line ${index + 1}`}
                    type="number"
                    min={0}
                    step="0.01"
                    value={line.unitCost}
                    onChange={(event) => update(line.key, { unitCost: event.target.value })}
                    invalid={Boolean(fieldError('UnitCost'))}
                    feedbackInvalid={fieldError('UnitCost')}
                  />
                ) : (
                  <span aria-label={`${unitValue.label} of line ${index + 1}`}>{formatMoney(valueOf(line))}</span>
                )}
              </CTableDataCell>
              <CTableDataCell className="text-end">{formatMoney(lineTotal(Number(line.quantity), valueOf(line)))}</CTableDataCell>
              <CTableDataCell className="text-end">
                <CButton
                  color="danger"
                  variant="ghost"
                  size="sm"
                  aria-label={`Remove line ${index + 1}`}
                  disabled={lines.length === 1}
                  onClick={() => onChange(lines.filter((item) => item.key !== line.key))}
                >
                  ✕
                </CButton>
              </CTableDataCell>
            </CTableRow>
          )
        })}
      </CTableBody>
      <CTableFoot>
        <CTableRow>
          <CTableDataCell colSpan={2}>
            <CButton color="secondary" variant="outline" size="sm" onClick={() => onChange([...lines, newDraftLine()])}>
              Add line
            </CButton>
          </CTableDataCell>
          <CTableHeaderCell className="text-end">Total</CTableHeaderCell>
          <CTableHeaderCell className="text-end" data-testid="document-total">
            {formatMoney(documentTotal(lines.map((line) => ({ quantity: Number(line.quantity), unitValue: valueOf(line) }))))}
          </CTableHeaderCell>
          <CTableDataCell />
        </CTableRow>
      </CTableFoot>
    </CTable>
  )
}
