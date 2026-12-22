import { ChevronLeft, ChevronRight } from '@app/components/icons/fontAwesome'
import { Dropdown } from '@app/components/formControls'
import { Row, Show, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'

/** The numbers of rows a page can hold. */
export const CONTENT_PAGE_SIZES: readonly number[] = Object.freeze([4, 8, 12])

/** The number of rows on a page at first. */
export const CONTENT_DEFAULT_PAGE_SIZE = 4

interface ContentPagerProps {
  /** Id prefix of the bar (`pgVideos`): the buttons are `{id}Previous`, `{id}Next` and `{id}Page{n}`. */
  id: string
  /** What the rows are, in the plural, for the count text (`videos`). */
  noun: string
  pageIndex: number
  pageSize: number
  total: number
  onPageChange: (pageIndex: number) => void
  onPageSizeChange: (pageSize: number) => void
  /** The label of the page size drop-down; Rows Per Page when absent. */
  perPageLabel?: string
  /** What one row is, for the count text when the total is 1 (service); the plural 
oun when absent. */
  singularNoun?: string
  /** The page sizes of the drop-down; CONTENT_PAGE_SIZES when absent. */
  pageSizes?: readonly number[]
}

/** The bar under a card list: "Showing 1–4 of 8 videos" at the left, Previous, up to five numbered pages and Next in the middle, and Rows Per Page at the right. */
export function ContentPager({ id, noun, pageIndex, pageSize, total, onPageChange, onPageSizeChange, perPageLabel = 'Rows Per Page', singularNoun, pageSizes = CONTENT_PAGE_SIZES }: ContentPagerProps) {
  //#region Render
  const pageCount = Math.max(1, Math.ceil(total / pageSize))
  const firstPage = Math.max(0, Math.min(pageIndex - 2, pageCount - 5))
  const pageNumbers = Array.from({ length: Math.min(5, pageCount) }, (_, offset) => firstPage + offset)
  return (
    <Row justify="between" gap={3} wrap>
      <Text id={`${id}Showing`} size="sm" tone="muted">{total === 0 ? `No ${noun}` : `Showing ${intToText(pageIndex * pageSize + 1)}–${intToText(Math.min(total, (pageIndex + 1) * pageSize))} of ${intToText(total)} ${total === 1 ? (singularNoun ?? noun) : noun}`}</Text>
      <Show when={pageCount > 1}>
        <Row gap={1}>
          <Button id={`${id}Previous`} size="sm" variant="outline" aria-label="Previous Page" disabled={pageIndex === 0} startIcon={<Icon as={ChevronLeft} size="sm" />} onClick={() => { onPageChange(pageIndex - 1) }} />
          {pageNumbers.map((number) => (
            <Button key={number} id={`${id}Page${intToText(number)}`} size="sm" variant={number === pageIndex ? 'primary' : 'outline'} aria-label={`Page ${intToText(number + 1)}`} aria-current={number === pageIndex ? 'page' : undefined} onClick={() => { onPageChange(number) }}>{intToText(number + 1)}</Button>
          ))}
          <Button id={`${id}Next`} size="sm" variant="outline" aria-label="Next Page" disabled={pageIndex >= pageCount - 1} startIcon={<Icon as={ChevronRight} size="sm" />} onClick={() => { onPageChange(pageIndex + 1) }} />
        </Row>
      </Show>
      <Row gap={2}>
        <Text size="sm" tone="muted">{perPageLabel}</Text>
        <Dropdown
          name={`${id}PageSize`}
          label={perPageLabel}
          hideLabel
          options={pageSizes.map((size) => ({ id: intToText(size), value: intToText(size) }))}
          value={intToText(pageSize)}
          searchable={false}
          clearable={false}
          onValueChange={(next) => {
            const size = Number(next)
            if (pageSizes.includes(size)) onPageSizeChange(size)
          }}
        />
      </Row>
    </Row>
  )
  //#endregion
}
