import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { AssetService } from '../../services/asset.service';
import { NotificationService } from '../../services/notification.service';
import { ASSET_STATUS_CLASSES, ASSET_STATUS_LABELS, Asset, AssetStatus } from '../../services/asset.model';
import { matchesTokens, tokenize } from '../../services/search.util';
import { AssignDialogComponent } from '../assign-dialog/assign-dialog.component';
import { AddAssetDialogComponent } from '../add-asset-dialog/add-asset-dialog.component';

@Component({
  selector: 'app-asset-list',
  standalone: true,
  imports: [CommonModule, MatTableModule, MatButtonModule, MatIconModule, MatDialogModule],
  templateUrl: './asset-list.component.html',
  styleUrl: './asset-list.component.scss'
})
export class AssetListComponent implements OnInit {
  assets: Asset[] = [];
  displayedColumns: string[] = ['name', 'type', 'serialNumber', 'status', 'assignedTo', 'actions'];

  query = '';
  filtered: Asset[] = [];

  constructor(
    private assetService: AssetService,
    private dialog: MatDialog,
    private route: ActivatedRoute,
    private router: Router,
    private notify: NotificationService
  ) {}

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => {
      this.query = params.get('q') ?? '';
      this.applyFilter();
    });
    this.loadAssets();
  }

  applyFilter(): void {
    const tokens = tokenize(this.query);
    this.filtered = this.assets.filter((a) =>
      matchesTokens(tokens, a.name, a.type, a.serialNumber, a.assignedToEmployee?.fullName, this.statusLabel(a.status))
    );
  }

  clearSearch(): void {
    this.router.navigate([], { queryParams: { q: null }, queryParamsHandling: 'merge' });
  }

  loadAssets(): void {
    this.assetService.getAll().subscribe({
      next: (data) => {
        this.assets = data;
        this.applyFilter();
      },
      error: (err) => this.notify.error(err, 'Could not load assets.')
    });
  }

  statusLabel(status: AssetStatus): string {
    return ASSET_STATUS_LABELS[status] ?? 'Unknown';
  }

  statusClass(status: AssetStatus): string {
    return ASSET_STATUS_CLASSES[status] ?? '';
  }

  openAddAssetDialog(): void {
    const ref = this.dialog.open(AddAssetDialogComponent);

    ref.afterClosed().subscribe((newAsset) => {
      if (!newAsset) return;
      this.assetService.create(newAsset).subscribe({
        next: () => this.loadAssets(),
        error: (err) => this.notify.error(err, 'The asset could not be created.')
      });
    });
  }

  openManageDialog(asset: Asset): void {
    const ref = this.dialog.open(AssignDialogComponent, { data: { asset } });

    ref.afterClosed().subscribe((result) => {
      if (!result) return;

      if (result.action === 'assign') {
        this.assetService.assign(asset.id, result.employeeId).subscribe({
          next: () => this.loadAssets(),
          error: (err) => this.notify.error(err, 'The asset could not be assigned.')
        });
      } else if (result.action === 'return') {
        this.assetService.returnAsset(asset.id).subscribe({
          next: () => this.loadAssets(),
          error: (err) => this.notify.error(err, 'The asset could not be returned.')
        });
      }
    });
  }
}