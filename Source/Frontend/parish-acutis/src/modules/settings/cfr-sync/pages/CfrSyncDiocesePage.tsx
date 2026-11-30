import { CfrSyncView } from './partials/CfrSyncView'
import { CFR_SYNC_KINDS } from '../utils/cfrSyncUtils'

/** The CFR Sync - Diocese page (`/cfr-sync-diocese`, menu feature 10): dioceses and diocese users. Everything is in the shared view; this page only names its kind. */
export default function CfrSyncDiocesePage() {
  return <CfrSyncView config={CFR_SYNC_KINDS.Diocese} />
}
