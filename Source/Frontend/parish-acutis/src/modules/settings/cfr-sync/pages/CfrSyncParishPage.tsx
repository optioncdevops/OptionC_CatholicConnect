import { CfrSyncView } from './partials/CfrSyncView'
import { CFR_SYNC_KINDS } from '../utils/cfrSyncUtils'

/** The CFR Sync - Parish page (`/cfr-sync-parish`, menu feature 11): parishes, missions and parish users. Everything is in the shared view; this page only names its kind. */
export default function CfrSyncParishPage() {
  return <CfrSyncView config={CFR_SYNC_KINDS.Parish} />
}
