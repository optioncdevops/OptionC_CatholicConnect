import { useState } from 'react'
import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { Building2, HandHeart } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon } from '@app/components/ui'
import { CongregationsTab } from './partials/CongregationsTab'
import { ReligiousServingTab } from './partials/ReligiousServingTab'

const PAGE_TITLE = 'Religious Congregations'

/** The tabs of the page (README 7.3). */
type ReligiousCongregationsTab = 'congregations' | 'serving'

/**
 * Religious Congregations (`/religious-congregations`, feature 113, decision RC12): read only, the parish reads and never writes (the diocese and the congregation keep the
 * data). Tab Congregations: the congregations linked to the parish, with a house or a work in it; tab Religious Serving Here: the religious currently assigned to the parish,
 * its institutions or the works located in it.
 */
export default function ReligiousCongregationsPage() {
  //#region States
  const [tab, setTab] = useState<ReligiousCongregationsTab>('congregations')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <ButtonNavbar<ReligiousCongregationsTab>
          id="navReligiousCongregations"
          ariaLabel="Choose List"
          items={[
            { key: 'congregations', id: 'tabCongregations', label: 'Congregations', icon: <Icon as={Building2} /> },
            { key: 'serving', id: 'tabReligiousServingHere', label: 'Religious Serving Here', icon: <Icon as={HandHeart} /> },
          ]}
          value={tab}
          onChange={setTab}
        />
      </PagePanel>
      {tab === 'congregations' && <CongregationsTab pageTitle={PAGE_TITLE} />}
      {tab === 'serving' && <ReligiousServingTab pageTitle={PAGE_TITLE} />}
    </Stack>
  )
  //#endregion
}
