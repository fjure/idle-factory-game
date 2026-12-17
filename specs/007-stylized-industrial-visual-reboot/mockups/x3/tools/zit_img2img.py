"""Write an API-format ComfyUI workflow: Z-Image-Turbo image-to-image (keeps the Blender composition).
usage: python zit_img2img.py <input_name_in_comfy_input> <out.json> <seed> <denoise> <prefix> <prompt...>"""
import json, sys
img, out, seed, den, prefix = sys.argv[1], sys.argv[2], int(sys.argv[3]), float(sys.argv[4]), sys.argv[5]
prompt = " ".join(sys.argv[6:])
wf = {
 "1": {"class_type": "UNETLoader", "inputs": {"unet_name": "z_image_turbo_bf16.safetensors", "weight_dtype": "default"}},
 "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": "qwen_3_4b.safetensors", "type": "lumina2", "device": "default"}},
 "3": {"class_type": "VAELoader", "inputs": {"vae_name": "ae.safetensors"}},
 "4": {"class_type": "LoadImage", "inputs": {"image": img}},
 "5": {"class_type": "VAEEncode", "inputs": {"pixels": ["4", 0], "vae": ["3", 0]}},
 "6": {"class_type": "CLIPTextEncode", "inputs": {"text": prompt, "clip": ["2", 0]}},
 "7": {"class_type": "ConditioningZeroOut", "inputs": {"conditioning": ["6", 0]}},
 "8": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["1", 0], "shift": 3}},
 "9": {"class_type": "KSampler", "inputs": {"model": ["8", 0], "positive": ["6", 0], "negative": ["7", 0], "latent_image": ["5", 0],
       "seed": seed, "steps": 8, "cfg": 1, "sampler_name": "res_multistep", "scheduler": "simple", "denoise": den}},
 "10": {"class_type": "VAEDecode", "inputs": {"samples": ["9", 0], "vae": ["3", 0]}},
 "11": {"class_type": "SaveImage", "inputs": {"images": ["10", 0], "filename_prefix": prefix}},
}
json.dump(wf, open(out, "w"), indent=1)
