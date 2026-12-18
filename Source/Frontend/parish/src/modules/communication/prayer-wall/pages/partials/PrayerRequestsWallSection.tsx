import { HandHeart } from '@app/components/icons/fontAwesome'
import { PortalCard } from '@app/components/portal'
import { SplitGrid } from '@app/components/prayer'
import { Icon } from '@app/components/ui'
import { MyPrayerRequestsSection } from './MyPrayerRequestsSection'
import { PrayerRequestForm } from './PrayerRequestForm'
import { PrayerWallSection } from './PrayerWallSection'

interface PrayerRequestsWallSectionProps {
  pageTitle: string
  canWrite: boolean
}

/**
 * Prayer Requests & Wall tab, in the order of the parish prototype: the Prayer Wall on the wide side,
 * the Submit A Prayer Request form and the member's own requests stacked on the narrow side.
 */
export function PrayerRequestsWallSection({ pageTitle, canWrite }: PrayerRequestsWallSectionProps) {
  //#region Render
  return (
    <SplitGrid
      main={<PrayerWallSection pageTitle={pageTitle} canWrite={canWrite} />}
      side={(
        <>
          {canWrite ? (
            <PortalCard id="cardSubmitPrayerRequest" icon={<Icon as={HandHeart} size="md" />} title="Submit A Prayer Request">
              <PrayerRequestForm pageTitle={pageTitle} showCancel={false} />
            </PortalCard>
          ) : null}
          <MyPrayerRequestsSection pageTitle={pageTitle} canWrite={canWrite} />
        </>
      )}
    />
  )
  //#endregion
}
