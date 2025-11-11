import os
from pathlib import Path
from typing import Tuple, Dict, Any
import numpy as np
import cv2
import open3d as o3d
from ultralytics import YOLO

# config

# this must be the path were scan data is located
# there need to be subfolders of the form "rgb_000000", "rgb_000001", etc. and
# "depth_000000", "depth_000001", etc. (Not sure how many of those)
scan_path_config = Path("Z:/")

yolo_model_path_config = f"{os.path.dirname(os.path.realpath(__file__))}/v_3/model.pt"


def visualize_mask_overlay(
        cv_rgb: np.ndarray, mask: np.ndarray,
        color: Tuple[int, int, int] = (0, 255, 0), alpha: float = 0.5
) -> np.ndarray:
    overlay_img = cv_rgb.copy()
    # Ensure mask is boolean
    mask_bool = mask > 0
    # Apply alpha blending
    overlay_img[mask_bool] = (overlay_img[mask_bool] * (1 - alpha) + np.array(color) * alpha).astype(np.uint8)
    cv2.imshow("visu mask", overlay_img)
    cv2.waitKey(0)


class PlanarSurfaceAnalyzer:
    def __init__(self, yolo_model_path: str, config: Dict[str, Any] = None):
        self.yolo_model = YOLO(yolo_model_path)
        self.config = {
            "depth_scale": 1000.0,
            "dbscan_eps": 0.01,
            "dbscan_min_points": 10,
            "plane_distance_threshold": 0.008,
            "plane_ransac_n": 5,
            "plane_iterations": 100,
            "plane_probability": 0.999,
            "visualize": True,
            'intrins': {
                "height": 480,
                "intrinsic_matrix":
                    [
                        607.79901123046875,
                        0.0,
                        0.0,
                        0.0,
                        606.4635009765625,
                        0.0,
                        324.27264404296875,
                        237.63923645019531,
                        1.0
                    ],
                "width": 640
            }
        }
        if config:
            self.config.update(config)
        self._get_cam_intrins()

    def _get_cam_intrins(self):
        # Extract intrinsic parameters
        intrins_data = self.config['intrins']
        width = intrins_data['width']
        height = intrins_data['height']
        K = np.array(intrins_data['intrinsic_matrix']).reshape(3, 3).T.astype(np.float64)
        self._intrins = o3d.camera.PinholeCameraIntrinsic(width, height, K)

    @staticmethod
    def get_rectangle_mask(binary_mask: np.ndarray) -> np.ndarray:
        contours, _ = cv2.findContours(
            binary_mask, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE
        )

        # Find the largest contour
        largest_contour = max(contours, key=cv2.contourArea)

        # Create an empty mask to draw the minimum area rectangle
        mask = np.zeros_like(binary_mask)

        # Draw the minimum area rectangle of the largest contour on the mask
        rect = cv2.minAreaRect(largest_contour)
        box = np.int0(cv2.boxPoints(rect))
        cv2.fillConvexPoly(mask, box, (255))
        return mask

    def get_mask_from_yolo(self, cv_rgb: np.ndarray):
        results = self.yolo_model.predict(cv_rgb, save=False)
        if results and len(results) > 0:
            result = results[0]
            if result.masks is not None and len(result.masks.data) > 0:
                mask_areas = [mask.sum().item() for mask in result.masks.data]
                best_idx = np.argmax(mask_areas)
                biggest_mask = result.masks.data[best_idx].cpu().numpy()
                mask = (biggest_mask * 255).astype(np.uint8)
                rectangle_mask = self.get_rectangle_mask(mask)
                # visualize_mask_overlay(cv_rgb, rectangle_mask)

                return rectangle_mask
        return None

    def pcl_from_rgbd(self, color_img, depth_img, mask):
        if mask is not None:
            depth_img = np.where(mask > 0, depth_img, 0)

        depth_o3d = o3d.geometry.Image(depth_img.astype(np.uint16))
        color_o3d = o3d.geometry.Image(cv2.cvtColor(color_img, cv2.COLOR_BGR2RGB))
        rgbd = o3d.geometry.RGBDImage.create_from_color_and_depth(
            color_o3d,
            depth_o3d,
            depth_scale=self.config["depth_scale"],
            convert_rgb_to_intensity=False,
        )

        pcd = o3d.geometry.PointCloud.create_from_rgbd_image(rgbd, self._intrins)
        pcd.estimate_normals()
        return pcd

    def cluster_cloud(self, pcl_in: o3d.geometry.PointCloud) -> o3d.geometry.PointCloud:
        labels = pcl_in.cluster_dbscan(
            eps=self.config["dbscan_eps"], min_points=self.config["dbscan_min_points"]
        )
        labels = np.asarray(labels)
        if len(labels) == 0 or np.all(labels == -1):
            return pcl_in
        unique_labels, counts = np.unique(labels[labels != -1], return_counts=True)
        biggest_cluster_label = unique_labels[counts.argmax()]
        biggest_cluster_indices = np.where(labels == biggest_cluster_label)[0]
        return pcl_in.select_by_index(biggest_cluster_indices)

    def plane_segmentation(
            self, pcl_in: o3d.geometry.PointCloud, max_planes: int = 3
    ) -> Tuple[o3d.geometry.PointCloud, np.ndarray]:
        remaining_cloud = pcl_in
        largest_area = 0
        best_inlier_cloud = None
        best_plane_model = None

        for _ in range(max_planes):
            # Segment a plane
            plane_model, inliers = remaining_cloud.segment_plane(
                distance_threshold=self.config["plane_distance_threshold"],
                ransac_n=self.config["plane_ransac_n"],
                num_iterations=self.config["plane_iterations"],
                probability=self.config["plane_probability"],
            )

            if len(inliers) < 50:  # skip very small planes
                break

            inlier_cloud = remaining_cloud.select_by_index(inliers)
            remaining_cloud = remaining_cloud.select_by_index(inliers, invert=True)

            # Compute projected area
            points = np.asarray(inlier_cloud.points)
            normal = plane_model[:3]
            # Project points onto plane
            d = plane_model[3]
            # Remove plane offset for projection
            proj_points = points - np.outer(
                (points @ normal + d) / (normal @ normal), normal
            )
            # Use PCA to get bounding rectangle in plane
            cov = np.cov(proj_points.T)
            eigvals, eigvecs = np.linalg.eigh(cov)
            # Area ≈ product of sqrt of two largest eigenvalues
            area = np.sqrt(eigvals[-1]) * np.sqrt(eigvals[-2])

            if area > largest_area:
                largest_area = area
                best_inlier_cloud = inlier_cloud
                best_plane_model = plane_model

        return best_inlier_cloud, best_plane_model

    def crop_around_plane(self, pcl_in, plane_cloud, margin=0.005):
        aabb = plane_cloud.get_axis_aligned_bounding_box()
        aabb = aabb.scale(1 + margin, aabb.get_center())
        return pcl_in.crop(aabb)

    def crop_with_expanded_z(self, full_pcd, plane_pcl, z_scale=1.0):
        # Get OBB of plane points
        obb = plane_pcl.get_oriented_bounding_box()

        # Convert to local coordinates of the OBB
        points_local = np.asarray(plane_pcl.points) - obb.center
        R = obb.R  # Rotation matrix of OBB
        points_local = (R.T @ points_local.T).T  # Rotate into OBB frame

        # Compute extents in local frame
        min_extent = points_local.min(axis=0)
        max_extent = points_local.max(axis=0)

        # Expand Z extent (Z is the smallest dimension usually)
        z_idx = np.argmin(max_extent - min_extent)  # Find min dimension
        min_extent[z_idx] *= z_scale
        max_extent[z_idx] *= z_scale

        # Rebuild OBB with new extents
        new_extent = max_extent - min_extent
        expanded_obb = o3d.geometry.OrientedBoundingBox(obb.center, obb.R, new_extent)

        # Crop the full point cloud
        cropped_pcd = full_pcd.crop(expanded_obb)
        return cropped_pcd

    def project_to_plane(
            self, points: np.ndarray, plane_model: np.ndarray
    ) -> np.ndarray:
        """
        Projects 3D points onto the plane defined by plane_model and returns 2D coordinates
        in the plane's local frame.
        """
        a, b, c, d = plane_model
        normal = np.array([a, b, c])
        normal = normal / np.linalg.norm(normal)

        # Choose arbitrary axes in the plane
        # u is perpendicular to normal
        u = np.cross(normal, [1, 0, 0])
        if np.linalg.norm(u) < 1e-3:
            u = np.cross(normal, [0, 1, 0])
        u = u / np.linalg.norm(u)
        v = np.cross(normal, u)

        # Project points to plane
        points_proj = points - (points @ normal + d)[:, None] * normal[None, :]
        points_2d = np.stack([points_proj @ u, points_proj @ v], axis=-1)
        return points_2d

    def compute_area_2d(self, points_2d: np.ndarray) -> float:
        """
        Computes the convex hull area of 2D points.
        """
        if len(points_2d) < 3:
            return 0.0
        hull = cv2.convexHull(points_2d.astype(np.float32))
        return cv2.contourArea(hull)

    def analyze(self, color_img, depth_img):
        mask = self.get_mask_from_yolo(color_img)
        if mask is None:
            print("No object detected.")
            return None, None

        # Full point cloud
        original_pcd = self.pcl_from_rgbd(color_img, depth_img, mask)
        clustered_pcd = self.cluster_cloud(original_pcd)

        # o3d.visualization.draw_geometries([original_pcd], window_name='original masked cloud')
        # o3d.visualization.draw_geometries([clustered_pcd], window_name='clustered cloud')
        # Plane segmentation
        plane_pcl_, plane_model_ = self.plane_segmentation(clustered_pcd)

        # o3d.visualization.draw_geometries([plane_pcl_], window_name='plane_pcl_ cloud')

        expanded_plane_pcl = self.crop_with_expanded_z(clustered_pcd, plane_pcl_)
        filtered_expanded_plane_pcl, _ = expanded_plane_pcl.remove_radius_outlier(
            nb_points=5, radius=0.005
        )
        # o3d.visualization.draw_geometries([expanded_plane_pcl], window_name='expanded_plane_pcl cloud')
        # Get plane equation coefficients
        a, b, c, d = plane_model_
        points = np.asarray(filtered_expanded_plane_pcl.points)
        distances = np.abs(
            a * points[:, 0] + b * points[:, 1] + c * points[:, 2] + d
        ) / np.sqrt(a ** 2 + b ** 2 + c ** 2)

        # On-plane (green) & off-plane (red) points
        inlier_mask = distances < self.config["plane_distance_threshold"]
        inlier_points = points[inlier_mask]
        outlier_points = points[~inlier_mask]

        # Filter outliers by cluster distance to inlier center
        if len(outlier_points) > 0:
            # Cluster the outliers
            outlier_pcd = o3d.geometry.PointCloud()
            outlier_pcd.points = o3d.utility.Vector3dVector(outlier_points)
            labels = np.array(
                outlier_pcd.cluster_dbscan(
                    eps=self.config["dbscan_eps"],
                    min_points=self.config["dbscan_min_points"],
                )
            )

            # Compute inlier center
            center_inlier = inlier_points.mean(axis=0)

            # Compute OBB to get largest extent
            obb = o3d.geometry.PointCloud()
            obb.points = o3d.utility.Vector3dVector(inlier_points)
            obb = obb.get_oriented_bounding_box()
            max_extent = obb.extent.max()
            distance_threshold = max_extent / 4.0

            # Keep only clusters close to inlier center
            filtered_indices = []
            for lbl in np.unique(labels):
                if lbl == -1:
                    continue
                cluster_indices = np.where(labels == lbl)[0]
                cluster_points = outlier_points[cluster_indices]
                cluster_center = cluster_points.mean(axis=0)
                if np.linalg.norm(cluster_center - center_inlier) < distance_threshold:
                    filtered_indices.extend(cluster_indices)

            outlier_points = (
                outlier_points[filtered_indices]
                if len(filtered_indices) > 0
                else np.empty((0, 3))
            )

        # Compute centers
        center_all = points.mean(axis=0)
        center_red = (
            outlier_points.mean(axis=0) if len(outlier_points) > 0 else center_all
        )

        # Compute projected areas
        proj_expanded = self.project_to_plane(points, plane_model_)
        proj_red = (
            self.project_to_plane(outlier_points, plane_model_)
            if len(outlier_points) > 0
            else np.zeros((0, 2))
        )

        area_total = self.compute_area_2d(proj_expanded)
        area_red = self.compute_area_2d(proj_red)
        inflation_ratio = area_red / area_total if area_total > 0 else 0.0

        print(f"Battery Surface total area: {area_total:.6f} m²")
        print(f"Detected Inflation area: {area_red:.6f} m²")
        print(f"Relative Inflation area: {inflation_ratio * 100:.2f}%")

        if inflation_ratio > 0.1:  # 10% threshold
            print("X" * 50)
            print(f"Inflation detected! {100 * inflation_ratio} %")
            print("X" * 50)
            return True

        print("-" * 50)

        if self.config["visualize"]:
            inlier_pcd = o3d.geometry.PointCloud()
            inlier_pcd.points = o3d.utility.Vector3dVector(inlier_points)
            inlier_pcd.paint_uniform_color([0, 1, 0])  # Green

            outlier_pcd_vis = o3d.geometry.PointCloud()
            outlier_pcd_vis.points = o3d.utility.Vector3dVector(outlier_points)
            outlier_pcd_vis.paint_uniform_color([1, 0, 0])  # Red

            center_pcd = o3d.geometry.PointCloud()
            center_pcd.points = o3d.utility.Vector3dVector([center_all])
            center_pcd.paint_uniform_color([0, 0, 0])  # Black

            center_red_pcd = o3d.geometry.PointCloud()
            center_red_pcd.points = o3d.utility.Vector3dVector([center_red])
            center_red_pcd.paint_uniform_color([1, 0, 1])  # Magenta

            o3d.visualization.draw_geometries(
                [clustered_pcd, inlier_pcd, outlier_pcd_vis]
            )
        return False


if __name__ == "__main__":

    current_dir = Path(__file__).parent
    # yolo_model_path_ = "C:/Users/TimHeide/Downloads/v_3/v_3/model.pt"
    yolo_model_path_ = yolo_model_path_config

    # scan_path = Path("Z:/")
    scan_path = scan_path_config

    # Run your analyzer
    analyzer = PlanarSurfaceAnalyzer(
        yolo_model_path_, config={"visualize": True}
    )
    print(scan_path)
    # Loop through subfolders (e.g., rgb_000000, rgb_000001, ...)
    for rgb_folder in sorted(scan_path.glob("rgb_*")):
        if not rgb_folder.is_dir():
            continue

        img_files = sorted(rgb_folder.glob("*.jpg"))

        for img_file in img_files[200:300]:  # Check if folder is not empty
            img_name = img_file.stem

            # Load RGB and depth images
            img_rgb = cv2.imread(f"{scan_path}/rgb_000000/{img_name}.jpg")
            img_depth = cv2.imread(
                f"{scan_path}/depth_000000/{img_name}.png", cv2.IMREAD_ANYDEPTH
            )

            is_inflated = analyzer.analyze(img_rgb, img_depth)
        else:
            print("No images found in the folder!")
