import { Tag, Tags } from '@app/components/icons/fontAwesome'
import { Stack } from '@app/components/layout'
import { ButtonNavbar, Icon, TabPanel, type ButtonNavbarItem } from '@app/components/ui'
import type { StoreMasterTab as StoreMasterSubTab } from '../../types/VirtualStore.types'
import { StaffCategoriesTab } from './StaffCategoriesTab'
import { StaffUnitsTab } from './StaffUnitsTab'

//#region Tabs
const SUB_TABS: ButtonNavbarItem<StoreMasterSubTab>[] = [
  { key: 'category', id: 'tabStoreMasterCategory', label: 'Category', icon: <Icon as={Tags} /> },
  { key: 'unit', id: 'tabStoreMasterUnit', label: 'Unit', icon: <Icon as={Tag} /> },
]
//#endregion

export interface StoreMasterTabProps {
  pageTitle: string
  subTab: StoreMasterSubTab
  /** The count of presses of the Add Category or Add Unit button of the page header: the open sub-tab opens its dialog when it changes. */
  addRequest: number
  onSubTabChange: (tab: StoreMasterSubTab) => void
}

/**
 * The Master tab of the Parish Store page: the master data of the store in two sub-tabs, Category (the item categories of the parish) and Unit (the item units: the system units and the parish's own). The add buttons are in the page header.
 */
export function StoreMasterTab({ pageTitle, subTab, addRequest, onSubTabChange }: StoreMasterTabProps) {
  //#region Render
  return (
    <Stack gap={4}>
      <ButtonNavbar id="navStoreMaster" ariaLabel="Choose Master Section" items={SUB_TABS} value={subTab} onChange={onSubTabChange} />
      <TabPanel tabsId="tabsStoreMaster" tabKey={subTab} tabId={SUB_TABS.find((item) => item.key === subTab)?.id}>
        {subTab === 'category' ? <StaffCategoriesTab pageTitle={pageTitle} canWrite addRequest={addRequest} /> : null}
        {subTab === 'unit' ? <StaffUnitsTab pageTitle={pageTitle} canWrite addRequest={addRequest} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}
