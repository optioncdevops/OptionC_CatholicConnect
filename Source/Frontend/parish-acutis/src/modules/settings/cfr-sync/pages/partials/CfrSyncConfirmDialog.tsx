import { RefreshCw } from '@app/components/icons/fontAwesome'
import { Stack, Text } from '@app/components/layout'
import { ConfirmDialog, Icon } from '@app/components/ui'
import type { CfrSyncPending } from '../../types/CfrSync.types'
import { CFR_SYNC_PASSWORD_NOTICE, cfrSyncConfirmCopy, type CfrSyncKindConfig } from '../../utils/cfrSyncUtils'

interface CfrSyncConfirmDialogProps {
  config: CfrSyncKindConfig
  /** What is about to be sent; `undefined` closes the dialog. */
  pending: CfrSyncPending | undefined
  loading: boolean
  onConfirm: () => void
  onCancel: () => void
}

/** The question before every real push to CFR: it says what will be sent and that the user passwords go along with the users. A preview sends nothing and is never asked. */
export function CfrSyncConfirmDialog({ config, pending, loading, onConfirm, onCancel }: CfrSyncConfirmDialogProps) {
  //#region Render
  const copy = pending ? cfrSyncConfirmCopy(config, pending) : undefined
  return (
    <ConfirmDialog
      id="dlgCfrSyncConfirm"
      open={pending !== undefined}
      title={copy?.title ?? 'Sync'}
      message={(
        <Stack gap={2}>
          {copy?.lines.map((line) => <Text key={line} size="sm" weight={line === CFR_SYNC_PASSWORD_NOTICE ? 'semibold' : 'normal'} tone={line === CFR_SYNC_PASSWORD_NOTICE ? 'danger' : 'muted'}>{line}</Text>)}
        </Stack>
      )}
      confirmLabel={copy?.confirmLabel ?? 'Sync'}
      confirmIcon={<Icon as={RefreshCw} />}
      loading={loading}
      onConfirm={onConfirm}
      onCancel={onCancel}
    />
  )
  //#endregion
}
