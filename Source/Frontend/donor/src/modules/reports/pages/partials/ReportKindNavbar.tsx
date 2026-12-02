import type { ReactNode } from 'react'
import { Coins, Gift } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon } from '@app/components/ui'
import { REPORT_KIND_TABS, type ReportKindTab } from '../../utils/reportUtils'

/** The icon of each report kind button, by key (chosen here, in code). */
const KIND_ICONS: Record<ReportKindTab, ReactNode> = {
  cash: <Icon as={Coins} />,
  gifts: <Icon as={Gift} />,
}

interface ReportKindNavbarProps {
  /** Id of the row of buttons (`navEventDonation`). */
  id: string
  value: ReportKindTab
  onChange: (tab: ReportKindTab) => void
}

/** The Cash/Online Transfers and Gifts buttons shared by the four donation report pages (the legacy FilterId 1 and 2). */
export function ReportKindNavbar({ id, value, onChange }: ReportKindNavbarProps) {
  return <ButtonNavbar id={id} ariaLabel="Choose Report Type" items={REPORT_KIND_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: KIND_ICONS[item.key] }))} value={value} onChange={onChange} />
}
