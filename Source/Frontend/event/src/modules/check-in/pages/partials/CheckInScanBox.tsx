import { useRef, useState, type FormEvent } from 'react'
import { ScanLine } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, TextField } from '@app/components/form'
import { FilterAction, FilterBar } from '@app/components/layout'
import { Button, PrimaryCard, Icon } from '@app/components/ui'
import { useScanCheckIn } from '../../hooks/useCheckIn'
import type { CheckInAttendee } from '../../types/CheckIn.types'
import { CHECK_IN_FIELD_LIMITS, validateAttendeeCode } from '../../validators/CheckIn.validator'

export interface CheckInScanBoxProps {
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  /** The event whose attendees are checked in. */
  eventId: number
  /** Called with the attendee the API checked in, so the page can keep showing the last one. */
  onCheckedIn: (attendee: CheckInAttendee) => void
}

/**
 * The scan box: a keyboard-wedge scanner types the code and presses Enter (the form submits), or the person types it and presses Check In. The
 * API's message is shown unchanged; on success the box is cleared and focused again for the next code.
 */
export function CheckInScanBox({ pageTitle, eventId, onCheckedIn }: CheckInScanBoxProps) {
  //#region Hooks
  const scan = useScanCheckIn()
  const inputRef = useRef<HTMLInputElement>(null)
  const sendingRef = useRef(false)
  //#endregion

  //#region States
  const [code, setCode] = useState('')
  //#endregion

  //#region Handlers
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    // A second Enter (scanner or key repeat) while the first code is still being checked in must not send the same code again.
    if (scan.isPending || sendingRef.current) return
    const refused = validateAttendeeCode(code)
    if (refused) {
      notify.error(pageTitle, refused)
      inputRef.current?.focus()
      return
    }
    const attendeeCode = code.trim()
    sendingRef.current = true
    setCode('')
    scan.mutate({ eventId, attendeeCode }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        onCheckedIn(result.data)
      },
      onError: (e) => {
        notify.failure(pageTitle, e)
      },
      onSettled: () => {
        sendingRef.current = false
        inputRef.current?.focus()
      },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Scan Ticket">
      <Form id="formCheckInScan" onSubmit={submit}>
        <FilterBar>
          <TextField
            ref={inputRef}
            id="txtAttendeeCode"
            label="Scan Or Enter Ticket Code"
            placeholder="Enter ticket code"
            autoFocus
            autoComplete="off"
            maxLength={CHECK_IN_FIELD_LIMITS.attendeeCode}
            value={code}
            onChange={(e) => { setCode(e.target.value) }}
          />
          <FilterAction>
            <Button id="btnCheckIn" type="submit" variant="primary" startIcon={<Icon as={ScanLine} />} loading={scan.isPending}>Check In</Button>
          </FilterAction>
        </FilterBar>
      </Form>
    </PrimaryCard>
  )
  //#endregion
}
