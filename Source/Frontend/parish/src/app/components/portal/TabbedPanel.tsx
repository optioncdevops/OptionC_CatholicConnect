import type { ReactNode } from 'react'
import { Tabs, TabPanel, type TabItem } from '@app/components/ui'

export interface TabbedPanelProps<K extends string> {
  /** Id of the tab strip (`navReligiousCongregations`); the panel and tab ids build on it. */
  id: string
  items: TabItem<K>[]
  value: K
  onChange: (key: K) => void
  /** The content of the chosen tab (a table drawn with `embedded`, a form, cards). */
  children?: ReactNode
}

/**
 * The folder tabs and the content of the chosen tab drawn as ONE panel: the strip sits right on the panel, the active tab joins it, and the panel has one border and rounded lower corners with a square upper left corner under the first tab, so
 * the tabs and what they show read as a single object. The content has the same padding as a card body (a table drawn with `embedded` then sits inside it like in a `PortalCard`). Put a table inside with `embedded` so it adds no second frame.
 */
export function TabbedPanel<K extends string>({ id, items, value, onChange, children }: TabbedPanelProps<K>) {
  return (
    <div className="flex min-w-0 flex-col">
      <Tabs<K> id={id} items={items} value={value} onChange={onChange} />
      <TabPanel tabsId={id} tabKey={value} tabId={items.find((item) => item.key === value)?.id} className="min-w-0 px-4 py-4 sm:px-5 rounded-b-xl rounded-tr-xl border border-t-0 border-line-strong bg-surface shadow-[0_1px_2px_rgb(16_24_40/0.04)] dark:bg-surface-raised">{children}</TabPanel>
    </div>
  )
}
