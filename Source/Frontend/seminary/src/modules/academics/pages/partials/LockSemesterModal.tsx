import { useEffect, useState } from 'react'
import { Lock, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { CommonCheckbox } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal, Skeleton } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useLockPreview, useLockSemester } from '../../hooks/useAcademics'
import type { Semester } from '../../types/Academics.types'
import { semesterLabel } from '../../utils/academicsUtils'

const TITLE = 'Lock Semester'

/**
 * Lock Semester (Administration group): the courses with missing grades are listed; Lock is blocked while any grade is missing unless "Lock Anyway With
 * Incomplete Marked" is ticked (the missing grades become I). After the lock grades can no longer change and the credits are totalled on the transcripts.
 */
export function LockSemesterModal({ semester, onClose }: { semester: Semester | null; onClose: () => void }) {
  //#region Hooks
  const { data: preview, isLoading } = useLockPreview(semester?.id, semester !== null)
  const lock = useLockSemester()
  //#endregion

  //#region States
  const [markIncomplete, setMarkIncomplete] = useState(false)
  //#endregion

  //#region Effects
  useEffect(() => { if (semester) setMarkIncomplete(false) }, [semester])
  //#endregion

  //#region Handlers
  const missing = preview?.missing ?? []
  const blocked = missing.length > 0 && !markIncomplete
  const handleLock = () => {
    if (!semester) return
    lock.mutate({ semesterId: semester.id, markIncomplete }, {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgLockSemester"
      open={semester !== null}
      onClose={onClose}
      title={`${TITLE} · ${semester ? semesterLabel(semester) : ''}`}
      description="After the lock, grades can no longer change and the credits are totalled on the transcripts."
      footer={(
        <>
          <Button id="btnConfirmLock" variant="danger" startIcon={<Icon as={Lock} />} loading={lock.isPending} disabled={blocked || isLoading} onClick={handleLock}>Lock</Button>
          <Button id="btnCancelLock" variant="outline" startIcon={<Icon as={X} />} disabled={lock.isPending} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Show when={isLoading}><Skeleton height="md" /></Show>
        <Show when={!isLoading && missing.length === 0}>
          <Alert tone="success" title="Every Grade Is In">The semester can be locked.</Alert>
        </Show>
        <Show when={missing.length > 0}>
          <Alert tone="warning" title="Courses With Missing Grades">
            <Stack gap={1}>
              {missing.map((row) => <Text key={row.code}>{row.code} · {row.title}: {intToText(row.missing)} missing</Text>)}
            </Stack>
          </Alert>
          <CommonCheckbox name="chkLockIncomplete" label="Lock Anyway With Incomplete Marked" helperText="The missing grades are recorded as I (Incomplete)." checked={markIncomplete} onCheckedChange={setMarkIncomplete} />
        </Show>
      </Stack>
    </Modal>
  )
  //#endregion
}
