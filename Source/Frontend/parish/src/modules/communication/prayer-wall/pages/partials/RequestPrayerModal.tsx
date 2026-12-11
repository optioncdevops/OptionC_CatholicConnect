import { HandHeart } from '@app/components/icons/fontAwesome'
import { Icon, Modal } from '@app/components/ui'
import { PrayerRequestForm } from './PrayerRequestForm'

interface RequestPrayerModalProps {
  pageTitle: string
  onClose: () => void
}

/** Modal wrapping PrayerRequestForm, opened from Request Prayer on Today, Prayer Wall, or My Prayer Requests. */
export function RequestPrayerModal({ pageTitle, onClose }: RequestPrayerModalProps) {
  return (
    <Modal id="dlgRequestPrayer" open onClose={onClose} title="Request Prayer" icon={<Icon as={HandHeart} />} size="lg">
      <PrayerRequestForm pageTitle={pageTitle} autoFocus onSuccess={onClose} onCancel={onClose} />
    </Modal>
  )
}
