import { HandHeart } from '@app/components/icons/fontAwesome'
import { SplitGrid } from '@app/components/prayer'
import { Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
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
            <Card id="cardSubmitPrayerRequest" title="Submit A Prayer Request" icon={<Icon as={HandHeart} />} header="line">
              <PrayerRequestForm pageTitle={pageTitle} showCancel={false} />
            </Card>
          ) : null}
          <MyPrayerRequestsSection pageTitle={pageTitle} canWrite={canWrite} />
        </>
      )}
    />
  )
  //#endregion
}
