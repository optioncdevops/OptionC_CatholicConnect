import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { Plus } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon, TabPanel, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { STAFF_RIGHTS_PATH, USER_DETAILS_TABS, USER_DETAILS_TITLE } from '../utils/seminariansUtils'
import { SeminariansTab } from './partials/SeminariansTab'
import { StaffTab } from './partials/StaffTab'
import { StaffFormModal } from './partials/StaffFormModal'

type TabKey = (typeof USER_DETAILS_TABS)[keyof typeof USER_DETAILS_TABS]

/**
 * User Details (menu feature 3): the tabs Staff and Seminarians. The page opens with the right on feature 3; the Staff tab is shown only when the menu also
 * holds Administration > Staff Rights (feature 12), the feature the Seminary API checks on every staff call. The tab is kept in the address (`?tab=`), so the
 * seminarian profile returns to the Seminarians tab.
 */
export default function UserDetailsPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const staffAccess = useFeatureAccess(STAFF_RIGHTS_PATH)
  const [adding, setAdding] = useState(false)
  //#endregion

  //#region Functions
  const tab: TabKey = staffAccess.canRead && params.get('tab') !== USER_DETAILS_TABS.seminarians ? USER_DETAILS_TABS.staff : USER_DETAILS_TABS.seminarians
  const items = [
    ...(staffAccess.canRead ? [{ key: USER_DETAILS_TABS.staff, id: 'tabStaff', label: 'Staff' }] : []),
    { key: USER_DETAILS_TABS.seminarians, id: 'tabSeminarians', label: 'Seminarians' },
  ]
  //#endregion

  //#region Handlers
  const handleTab = (key: TabKey) => { setParams({ tab: key }, { replace: true }) }
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={USER_DETAILS_TITLE}
        actions={tab === USER_DETAILS_TABS.staff && staffAccess.canWrite ? <Button id="btnAddStaff" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Staff</Button> : undefined}
      />
      <Tabs id="tabsUserDetails" value={tab} onChange={handleTab} items={items} />
      <Show when={tab === USER_DETAILS_TABS.staff}>
        <TabPanel tabsId="tabsUserDetails" tabKey={USER_DETAILS_TABS.staff} tabId="tabStaff">
          <StaffTab />
        </TabPanel>
      </Show>
      <Show when={tab === USER_DETAILS_TABS.seminarians}>
        <TabPanel tabsId="tabsUserDetails" tabKey={USER_DETAILS_TABS.seminarians} tabId="tabSeminarians">
          <SeminariansTab />
        </TabPanel>
      </Show>
      <StaffFormModal open={adding} staffId={null} onClose={() => { setAdding(false) }} />
    </Stack>
  )
  //#endregion
}
